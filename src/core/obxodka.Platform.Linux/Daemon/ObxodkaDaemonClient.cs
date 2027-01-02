using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using obxodka.Models;

namespace obxodka.Platforms.Linux.Daemon;

// асинхронный клиент для общения GUI/CLI с привилегированным сервисом obxodkad по Unix Domain Socket
[SupportedOSPlatform("linux")]
public sealed class ObxodkaDaemonClient(string? socketPath = null, TimeSpan? timeout = null)
{
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(5);

    public string SocketPath { get; } = string.IsNullOrWhiteSpace(socketPath)
        ? ObxodkaDaemonProtocol.ResolveSocketPath()
        : socketPath;

    public async Task<DaemonResponse?> PingAsync(CancellationToken ct = default)
    {
        if (!File.Exists(SocketPath))
        {
            return null;
        }

        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(800));
            return await SendCoreAsync(new DaemonRequest { Command = ObxodkaDaemonProtocol.CmdPing }, timeoutCts.Token)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SocketException or IOException or OperationCanceledException or JsonException)
        {
            return null;
        }
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        var resp = await PingAsync(ct).ConfigureAwait(false);
        return resp is { Ok: true };
    }

    public Task<DaemonResponse> PreflightAsync(CancellationToken ct = default) =>
        SendAsync(new DaemonRequest { Command = ObxodkaDaemonProtocol.CmdPreflight }, ct);

    public Task<DaemonResponse> DetectConflictAsync(CancellationToken ct = default) =>
        SendAsync(new DaemonRequest { Command = ObxodkaDaemonProtocol.CmdDetectConflict }, ct);

    public Task<DaemonResponse> GetStatusAsync(CancellationToken ct = default) =>
        SendAsync(new DaemonRequest { Command = ObxodkaDaemonProtocol.CmdStatus }, ct);

    public Task<DaemonResponse> StartVpnAsync(
        string serverIp,
        int serverPort,
        List<VpnServerDto> fallbacks,
        string? preferredProtocol = null,
        bool? killSwitch = null,
        bool? autoReconnect = null,
        bool? useAdblockDns = null,
        bool? blockIpv6 = null,
        string? jwtToken = null,
        string? password = null,
        string? vpnConfig = null,
        CancellationToken ct = default) =>
        SendAsync(new DaemonRequest
        {
            Command = ObxodkaDaemonProtocol.CmdStart,
            ServerIp = serverIp,
            ServerPort = serverPort,
            Fallbacks = fallbacks,
            PreferredProtocol = preferredProtocol,
            KillSwitch = killSwitch,
            AutoReconnect = autoReconnect,
            UseAdblockDns = useAdblockDns,
            BlockIpv6 = blockIpv6,
            JwtToken = jwtToken,
            Password = password,
            VpnConfig = vpnConfig
        }, ct);

    public Task<DaemonResponse> StopVpnAsync(CancellationToken ct = default) =>
        SendAsync(new DaemonRequest { Command = ObxodkaDaemonProtocol.CmdStop }, ct);

    private async Task<DaemonResponse> SendAsync(DaemonRequest request, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(_timeout);
        try
        {
            return await SendCoreAsync(request, timeoutCts.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SocketException or IOException or OperationCanceledException or JsonException)
        {
            return new DaemonResponse { Ok = false, Error = $"Ошибка связи с obxodkad: {ex.Message}" };
        }
    }

    private async Task<DaemonResponse> SendCoreAsync(DaemonRequest request, CancellationToken ct)
    {
        using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await socket.ConnectAsync(new UnixDomainSocketEndPoint(SocketPath), ct).ConfigureAwait(false);

        var stream = new NetworkStream(socket, ownsSocket: false);
        await using (stream.ConfigureAwait(false))
        {
            var json = JsonSerializer.Serialize(request, DaemonJsonContext.Default.DaemonRequest);
            var payload = Encoding.UTF8.GetBytes(json + "\n");
            await stream.WriteAsync(payload, ct).ConfigureAwait(false);
            await stream.FlushAsync(ct).ConfigureAwait(false);

            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
            var line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(line)
                ? new DaemonResponse { Ok = false, Error = "obxodkad вернул пустой ответ." }
                : JsonSerializer.Deserialize(line, DaemonJsonContext.Default.DaemonResponse)
                   ?? new DaemonResponse { Ok = false, Error = "Не удалось разобрать ответ obxodkad." };
        }
    }
}
