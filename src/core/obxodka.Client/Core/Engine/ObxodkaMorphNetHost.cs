namespace obxodka.Core;

//адаптер хоста клиентского движка obxodka для библиотеки morphnet.client
internal sealed class ObxodkaMorphNetHost : IMorphNetClientHost
{
    public static ObxodkaMorphNetHost Instance { get; } = new();

    public string PrimaryDomain => AppConfig.PrimaryDomain;

    public string? DirectServerSpkiPin => AppSecrets.DirectServerSpkiPin;

    public byte[]? DirectServerRealityPublicKey => null;

    public string? DirectOriginCertHash => OctopusEngine.DirectOriginCertHash;

    public string? DynamicSslPublicKeyHash => OctopusEngine.DynamicSslPublicKeyHash;

    public bool IsNodeByteCapped(string serverIp) =>
        OctopusEngine.IsNodeByteCapped(serverIp);

    public void MarkNodeByteCapped(string serverIp) =>
        OctopusEngine.MarkNodeByteCapped(serverIp);

    public bool IsUnhealthy(string ip) =>
        EdgeEndpointHealth.IsUnhealthy(ip);

    public void MarkUnhealthy(string ip, int ttlSeconds = 0, bool penalizeSubnet = false) =>
        EdgeEndpointHealth.MarkUnhealthy(ip, ttlSeconds > 0 ? ttlSeconds : 120, penalizeSubnet);

    public bool IsPrefixPenalized(IPAddress ip) =>
        EdgeEndpointHealth.IsPrefixPenalized(ip);

    public IReadOnlyList<IPAddress> FilterAndRotate(IReadOnlyList<IPAddress> ips) =>
        EdgeEndpointHealth.FilterAndRotate(ips is IPAddress[] arr ? arr : [.. ips]);

    public void ProtectSocket(Socket socket) =>
        OctopusEngine.Current.ProtectSocket(socket);

    public Task RegisterExternalEdgeAddressesAsync(IReadOnlyList<IPAddress> ips, CancellationToken ct) =>
        OctopusEngine.Current.RegisterExternalEdgeAddressesAsync(ips is IPAddress[] arr ? arr : [.. ips], ct);

    public string BuildAuthenticatedHandshakeString(
        string thumbprint,
        string? requestedIp,
        int ray,
        int mtu,
        uint sessionSeed,
        long timestampUnixSeconds,
        bool includePublicKey = false,
        int hydraSocketBudgetBytes = 0) =>
        OctopusEngine.Current.BuildAuthenticatedHandshakeString(
            thumbprint,
            requestedIp,
            ray,
            mtu,
            sessionSeed,
            timestampUnixSeconds,
            includePublicKey,
            hydraSocketBudgetBytes);

    public async Task<IPAddress?> ResolveHostAntiPoisonAsync(string host, CancellationToken ct) =>
        await ApiService.ResolveHostAntiPoisonAsync(host, ct).ConfigureAwait(false);

    public async Task<IPAddress[]> ResolveAllHostsAntiPoisonAsync(string host, CancellationToken ct) =>
        await ApiService.ResolveAllHostsAntiPoisonAsync(host, ct).ConfigureAwait(false);

    public void InvalidateHostCache(string host) =>
        ApiService.InvalidateHostCache(host);

    public bool IsInternalBrandHost(string host) =>
        SniEngine.IsInternalBrandHost(host);

    public List<SniWebSocketCandidate> BuildWebSocketCandidates(string serverIp, int serverPort, string? configuredSni) =>
        SniEngine.BuildWebSocketCandidates(serverIp, serverPort, configuredSni);

    public List<SniWebSocketCandidate> BuildXhttpCandidates(string serverIp, int serverPort, string? configuredSni) =>
        SniEngine.BuildXhttpCandidates(serverIp, serverPort, configuredSni);

    public SslClientAuthenticationOptions CreateSslOptions(
        string? targetSni,
        string? expectedCertHash,
        List<SslApplicationProtocol>? alpnProtocols = null,
        TlsBrowserProfile browserProfile = TlsBrowserProfile.Chrome) =>
        SslOptionsFactory.Create(targetSni, expectedCertHash, alpnProtocols, browserProfile);
}
