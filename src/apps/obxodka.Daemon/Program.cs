using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using obxodka.Client.Models;
using obxodka.Client.Platforms;
using obxodka.Config;
using obxodka.Core;
using obxodka.Core.Pipeline;
using obxodka.Models;
using obxodka.Platforms.Linux;
using obxodka.Platforms.Linux.Daemon;
using obxodka.Services;
using obxodka.Shared.MtuEngine;

namespace obxodka.Daemon;

// привилегированный фоновый сервис obxodkad для управления TUN, маршрутами, DNS и Kill Switch через Unix Domain Socket
[SupportedOSPlatform("linux")]
internal static class Program
{
    private static readonly Lock s_stateLock = new();
    private static readonly DaemonStatusDto s_status = new();
    private static uint? s_allowedUid;
    private static long s_lastDl;
    private static long s_lastUl;

    private static async Task<int> Main(string[] args)
    {
        if (!OperatingSystem.IsLinux())
        {
            await Console.Error.WriteLineAsync("obxodkad поддерживается только на Linux.").ConfigureAwait(false);
            return 1;
        }

        s_allowedUid = ResolveAllowedUid(args);

        var socketPath = ObxodkaDaemonProtocol.ResolveSocketPath();
        var socketDir = Path.GetDirectoryName(socketPath);
        if (!string.IsNullOrEmpty(socketDir))
        {
            _ = Directory.CreateDirectory(socketDir);
        }

        if (File.Exists(socketPath))
        {
            File.Delete(socketPath);
        }

        using var connectivity = new DaemonConnectivityService();
        PlatformServices.Init(
            new DaemonPreferencesService(),
            new DaemonSecureStorageService(),
            connectivity,
            new DaemonMainThreadService(),
            new DaemonDeviceInfoService());

        using var vpnService = new LinuxVpnService();
        using var orchestrator = new VpnSessionOrchestrator(vpnService, hookProcessExit: false);
        WireOrchestrator(orchestrator);

        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(socketPath));
        listener.Listen(16);

        if (s_allowedUid.HasValue && LinuxTunNative.GetEuid() == 0)
        {
            // при запуске через pkexec/sudo даём доступ к сокету строго аутентифицированному пользователю (0600)
            _ = LinuxPeerCredentials.Chown(socketPath, s_allowedUid.Value, 0);
            _ = LinuxPeerCredentials.Chmod(socketPath, 0b110_000_000);
        }
        else
        {
            // при запуске через systemd (Group=obxodka): доступ root и членам группы obxodka (0660)
            _ = LinuxPeerCredentials.Chmod(socketPath, 0b110_110_000);
        }

        using var shutdownCts = new CancellationTokenSource();
        using var sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
        {
            ctx.Cancel = true;
            shutdownCts.Cancel();
        });
        using var sigInt = PosixSignalRegistration.Create(PosixSignal.SIGINT, ctx =>
        {
            ctx.Cancel = true;
            shutdownCts.Cancel();
        });

        Console.WriteLine($"obxodkad listening on {socketPath} (net_admin={LinuxTunNative.HasNetAdminPrivilege()})");

        try
        {
            while (!shutdownCts.Token.IsCancellationRequested)
            {
                var client = await listener.AcceptAsync(shutdownCts.Token).ConfigureAwait(false);
                _ = Task.Run(() => HandleClientAsync(client, vpnService, orchestrator, shutdownCts.Token), shutdownCts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // штатное завершение
        }
        finally
        {
            await orchestrator.StopVpnAsync().ConfigureAwait(false);
            if (File.Exists(socketPath))
            {
                File.Delete(socketPath);
            }
        }

        return 0;
    }

    private static void WireOrchestrator(VpnSessionOrchestrator orchestrator)
    {
        orchestrator.OnStateChanged += state =>
        {
            lock (s_stateLock)
            {
                s_status.State = state.ToString();
                if (state == AppVpnState.Connected)
                {
                    s_status.AssignedIp = OctopusEngine.Current.AssignedIp;
                    s_status.ActiveProtocol = OctopusEngine.Current.ActiveProtocol ?? "AUTO";
                    s_status.Mtu = SmartMtuEngine.CurrentMtu;
                }
                else if (state is AppVpnState.Disconnected or AppVpnState.Error)
                {
                    s_status.AssignedIp = null;
                    s_status.DownloadBps = 0;
                    s_status.UploadBps = 0;
                }
            }
        };

        orchestrator.OnTrafficUpdated += stats =>
        {
            Interlocked.Exchange(ref s_lastDl, stats.DownloadSpeedBps);
            Interlocked.Exchange(ref s_lastUl, stats.UploadSpeedBps);
        };

        orchestrator.OnErrorOccurred += err =>
        {
            lock (s_stateLock)
            {
                s_status.LastError = err;
            }
        };

        orchestrator.OnForceLogoutRequested += msg =>
        {
            lock (s_stateLock)
            {
                s_status.State = nameof(AppVpnState.Error);
                s_status.LastError = msg;
            }
        };
    }

    private static async Task HandleClientAsync(
        Socket client,
        LinuxVpnService vpnService,
        VpnSessionOrchestrator orchestrator,
        CancellationToken ct)
    {
        using (client)
        {
            if (!IsPeerAuthorized(client))
            {
                return;
            }

            try
            {
                var stream = new NetworkStream(client, ownsSocket: false);
                await using (stream.ConfigureAwait(false))
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
                    var line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        return;
                    }

                    var req = JsonSerializer.Deserialize(line, DaemonJsonContext.Default.DaemonRequest);
                    var resp = req is null
                        ? new DaemonResponse { Ok = false, Error = "Некорректный JSON-запрос." }
                        : await DispatchAsync(req, vpnService, orchestrator).ConfigureAwait(false);

                    var json = JsonSerializer.Serialize(resp, DaemonJsonContext.Default.DaemonResponse);
                    var bytes = Encoding.UTF8.GetBytes(json + "\n");
                    await stream.WriteAsync(bytes, ct).ConfigureAwait(false);
                    await stream.FlushAsync(ct).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or JsonException or OperationCanceledException)
            {
                // клиент отключился или прислал битый пакет
            }
        }
    }

    // проверка прав вызывающего процесса через SO_PEERCRED (допускается только root или тот же uid/gid сокета)
    private static bool IsPeerAuthorized(Socket client)
    {
        if (!LinuxPeerCredentials.TryGetPeerCred(client, out var cred))
        {
            return false;
        }

        if (cred.Uid == 0 || cred.Uid == LinuxTunNative.GetEuid())
        {
            return true;
        }

        if (s_allowedUid.HasValue)
        {
            return cred.Uid == s_allowedUid.Value;
        }

        // при работе под systemd с Group=obxodka и chmod 0660 права проверяет ядро (включая supplementary groups)
        return true;
    }

    private static uint? ResolveAllowedUid(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "--owner-uid", StringComparison.Ordinal) &&
                uint.TryParse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture, out var parsedArg))
            {
                return parsedArg;
            }
        }

        var pkexecUid = Environment.GetEnvironmentVariable("PKEXEC_UID");
        if (uint.TryParse(pkexecUid, System.Globalization.CultureInfo.InvariantCulture, out var pUid) && pUid > 0)
        {
            return pUid;
        }

        var sudoUid = Environment.GetEnvironmentVariable("SUDO_UID");
        if (uint.TryParse(sudoUid, System.Globalization.CultureInfo.InvariantCulture, out var sUid) && sUid > 0)
        {
            return sUid;
        }

        return null;
    }

    private static async Task<DaemonResponse> DispatchAsync(
        DaemonRequest req,
        LinuxVpnService vpnService,
        VpnSessionOrchestrator orchestrator)
    {
        switch (req.Command)
        {
            case ObxodkaDaemonProtocol.CmdPing:
                return new DaemonResponse
                {
                    Ok = true,
                    HasNetAdmin = LinuxTunNative.HasNetAdminPrivilege(),
                    TunExists = File.Exists(LinuxTunNative.TunDevicePath),
                    Version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"
                };

            case ObxodkaDaemonProtocol.CmdPreflight:
            {
                var msg = await vpnService.RunNetworkPreflightAsync().ConfigureAwait(false);
                return new DaemonResponse { Ok = string.IsNullOrWhiteSpace(msg), Error = msg };
            }

            case ObxodkaDaemonProtocol.CmdDetectConflict:
                return new DaemonResponse { Ok = true, Message = vpnService.DetectConflictingVpn() };

            case ObxodkaDaemonProtocol.CmdStatus:
                return new DaemonResponse { Ok = true, Status = SnapshotStatus() };

            case ObxodkaDaemonProtocol.CmdStart:
            {
                if (string.IsNullOrWhiteSpace(req.ServerIp) || req.ServerPort <= 0)
                {
                    return new DaemonResponse { Ok = false, Error = "Не указан сервер VPN (serverIp/serverPort)." };
                }

                await ApplyClientPreferencesAndAuthAsync(req).ConfigureAwait(false);
                var fallbacks = req.Fallbacks ?? [];
                lock (s_stateLock)
                {
                    s_status.State = nameof(AppVpnState.Connecting);
                    s_status.LastError = null;
                }

                var serverIp = req.ServerIp;
                var serverPort = req.ServerPort;
                // запускаем подключение в фоне, чтобы RPC не блокировался на handshake/DNS и клиент не ловил таймаут
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await orchestrator.StartVpnAsync(serverIp, serverPort, fallbacks).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        lock (s_stateLock)
                        {
                            s_status.State = nameof(AppVpnState.Error);
                            s_status.LastError = ex.Message;
                        }
                    }
                });

                return new DaemonResponse { Ok = true, Status = SnapshotStatus() };
            }

            case ObxodkaDaemonProtocol.CmdStop:
                await orchestrator.StopVpnAsync().ConfigureAwait(false);
                return new DaemonResponse { Ok = true, Status = SnapshotStatus() };

            default:
                return new DaemonResponse { Ok = false, Error = $"Неизвестная команда: '{req.Command}'." };
        }
    }

    private static async Task ApplyClientPreferencesAndAuthAsync(DaemonRequest req)
    {
        if (req.KillSwitch.HasValue)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.KillSwitch, req.KillSwitch.Value);
        }

        if (req.AutoReconnect.HasValue)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.AutoReconnect, req.AutoReconnect.Value);
        }

        if (req.UseAdblockDns.HasValue)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.UseAdblockDns, req.UseAdblockDns.Value);
        }

        if (req.BlockIpv6.HasValue)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.BlockIpv6, req.BlockIpv6.Value);
        }

        if (!string.IsNullOrWhiteSpace(req.PreferredProtocol))
        {
            _ = ProtocolPipelineRegistry.SetPreferredProtocol(req.PreferredProtocol);
        }

        if (!string.IsNullOrWhiteSpace(req.JwtToken) || !string.IsNullOrWhiteSpace(req.VpnConfig))
        {
            await AuthManager.SaveSessionAsync(new UserSession
            {
                IsLoggedIn = true,
                JwtToken = req.JwtToken ?? string.Empty,
                Password = req.Password ?? string.Empty,
                VpnConfig = req.VpnConfig ?? string.Empty
            }).ConfigureAwait(false);
        }
    }

    private static DaemonStatusDto SnapshotStatus()
    {
        lock (s_stateLock)
        {
            return new DaemonStatusDto
            {
                State = s_status.State,
                StatusText = s_status.StatusText,
                AssignedIp = s_status.AssignedIp,
                NodeEndpoint = s_status.NodeEndpoint,
                ActiveProtocol = s_status.ActiveProtocol,
                Mtu = s_status.Mtu,
                DownloadBps = Interlocked.Read(ref s_lastDl),
                UploadBps = Interlocked.Read(ref s_lastUl),
                TotalDownloadBytes = OctopusEngine.Current.TotalBytesReceived,
                TotalUploadBytes = OctopusEngine.Current.TotalBytesSent,
                LastError = s_status.LastError
            };
        }
    }
}
