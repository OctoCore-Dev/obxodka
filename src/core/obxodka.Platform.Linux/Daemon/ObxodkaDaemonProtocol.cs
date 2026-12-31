using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using obxodka.Models;

namespace obxodka.Platforms.Linux.Daemon;

// единый источник истины для путей и IPC-команд между obxodkad, GUI и CLI
public static class ObxodkaDaemonProtocol
{
    public const string DefaultSocketPath = "/run/obxodka/obxodkad.sock";
    public const string SocketEnvVar = "OBXODKA_DAEMON_SOCKET";

    public const string CmdPing = "ping";
    public const string CmdPreflight = "preflight";
    public const string CmdDetectConflict = "detect_conflict";
    public const string CmdStatus = "status";
    public const string CmdStart = "start";
    public const string CmdStop = "stop";

    public static string ResolveSocketPath()
    {
        var env = Environment.GetEnvironmentVariable(SocketEnvVar);
        return string.IsNullOrWhiteSpace(env) ? DefaultSocketPath : env.Trim();
    }
}

public sealed class DaemonRequest
{
    public string Command { get; set; } = string.Empty;
    public string? ServerIp { get; set; }
    public int ServerPort { get; set; }
    public List<VpnServerDto>? Fallbacks { get; set; }
    public string? PreferredProtocol { get; set; }
    public bool? KillSwitch { get; set; }
    public bool? AutoReconnect { get; set; }
    public bool? UseAdblockDns { get; set; }
    public bool? BlockIpv6 { get; set; }
    public string? JwtToken { get; set; }
    public string? Password { get; set; }
    public string? VpnConfig { get; set; }
}

public sealed class DaemonResponse
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public string? Message { get; set; }
    public bool HasNetAdmin { get; set; }
    public bool TunExists { get; set; }
    public string? Version { get; set; }
    public DaemonStatusDto? Status { get; set; }
}

public sealed class DaemonStatusDto
{
    public string State { get; set; } = "Disconnected";
    public string StatusText { get; set; } = string.Empty;
    public string? AssignedIp { get; set; }
    public string? NodeEndpoint { get; set; }
    public string? ActiveProtocol { get; set; }
    public int Mtu { get; set; }
    public long DownloadBps { get; set; }
    public long UploadBps { get; set; }
    public long TotalDownloadBytes { get; set; }
    public long TotalUploadBytes { get; set; }
    public string? LastError { get; set; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DaemonRequest))]
[JsonSerializable(typeof(DaemonResponse))]
[JsonSerializable(typeof(DaemonStatusDto))]
[JsonSerializable(typeof(VpnServerDto))]
[JsonSerializable(typeof(List<VpnServerDto>))]
public sealed partial class DaemonJsonContext : JsonSerializerContext;

// получение uid/gid/pid подключившегося клиента через SO_PEERCRED на Linux Unix Domain Socket
[SupportedOSPlatform("linux")]
internal static partial class LinuxPeerCredentials
{
    private const int SolSocket = 1;
    private const int SoPeerCred = 17;

    [StructLayout(LayoutKind.Sequential)]
    internal struct UCred
    {
        public int Pid;
        public uint Uid;
        public uint Gid;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "getsockopt", SetLastError = true)]
    private static partial int GetSockOpt(int sockfd, int level, int optname, nint optval, ref uint optlen);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "chmod", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int Chmod(string pathname, uint mode);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "chown", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int Chown(string pathname, uint owner, uint group);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "getuid")]
    public static partial uint GetUid();

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", EntryPoint = "getegid")]
    public static partial uint GetEgid();

    public static bool TryGetPeerCred(Socket socket, out UCred cred)
    {
        cred = default;
        var optlen = (uint)Marshal.SizeOf<UCred>();
        var fd = (int)socket.Handle;
        unsafe
        {
            fixed (UCred* ptr = &cred)
            {
                return GetSockOpt(fd, SolSocket, SoPeerCred, (nint)ptr, ref optlen) == 0;
            }
        }
    }
}
