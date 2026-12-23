namespace obxodka.Client.Tests.Telemetry;

[Trait("Category", "Unit")]
public sealed class TelemetryFilterTests
{
    public TelemetryFilterTests() => TelemetryFilter.ResetHistory();

    [Theory]
    [InlineData("HTTP 429: Too Many Requests")]
    [InlineData("Server returned 429 TooManyRequests (Rate limit)")]
    [InlineData("Ошибка 429: слишком много запросов")]
    public void ShouldSendToServer_FiltersOutRateLimitNoise(string message)
    {
        var result = TelemetryFilter.ShouldSendToServer(message);
        Assert.False(result);
    }

    [Theory]
    [InlineData("HTTP 401: Unauthorized")]
    [InlineData("401 token expired during logout")]
    public void ShouldSendToServer_FiltersOutAuthExpirationNoise(string message)
    {
        var result = TelemetryFilter.ShouldSendToServer(message);
        Assert.False(result);
    }

    [Fact]
    public void ShouldSendToServer_FiltersOutCancellationExceptions()
    {
        var canceledEx = new OperationCanceledException("The operation was canceled.");
        var taskCanceledEx = new TaskCanceledException();

        Assert.False(TelemetryFilter.ShouldSendToServer("User stopped VPN", canceledEx));
        Assert.False(TelemetryFilter.ShouldSendToServer("Timeout abort", taskCanceledEx));
        Assert.False(TelemetryFilter.ShouldSendToServer("OperationCanceledException in stream"));
    }

    [Fact]
    public void ShouldSendToServer_FiltersOutAbortedSockets()
    {
        var socketEx = new SocketException((int)SocketError.OperationAborted);
        Assert.False(TelemetryFilter.ShouldSendToServer("Socket closed", socketEx));
    }

    [Theory]
    [InlineData(
        "[2026-11-07 06:20:58.805 UTC] [ERROR] [PLAY STORE VERSION CHECK ERROR] Connection failure | Exception: HttpRequestException: Connection failure")]
    [InlineData("[WINDOWS STORE CATALOG CHECK] Failed to fetch catalog")]
    [InlineData("[ANDROID UPDATE CHECK] Network timeout")]
    public void ShouldSendToServer_FiltersOutStoreUpdateCheckNoise(string message)
    {
        var result = TelemetryFilter.ShouldSendToServer(message);
        Assert.False(result);
    }

    [Fact]
    public void ShouldSendToServer_AllowsGenuineErrors()
    {
        var cryptoEx = new CryptographicException("Failed to decrypt server payload");
        Assert.True(TelemetryFilter.ShouldSendToServer("Decryption error", cryptoEx));

        var nullRefEx = new NullReferenceException("Wintun session was null");
        Assert.True(TelemetryFilter.ShouldSendToServer("Wintun failure", nullRefEx));
    }

    [Fact]
    public void ShouldSendToServer_DeduplicatesIdenticalErrorsWithinWindow()
    {
        var message = "Repeated tunnel socket failure #1";
        var ex = new InvalidOperationException("Fatal pipeline break");

        var first = TelemetryFilter.ShouldSendToServer(message, ex);
        Assert.True(first);

        var second = TelemetryFilter.ShouldSendToServer(message, ex);
        Assert.False(second);
    }

    [Theory]
    [InlineData("[SECURITY] CERT PINNING MISMATCH! Expected: FORGED_HASH_THAT_DOES_NOT_MATCH_THE_SERVER_KEY")]
    [InlineData("Pinned validation failed: FAKE_PIN")]
    [InlineData("[TEST-ONLY] Simulated ray desync")]
    public void ShouldSendToServer_FiltersOutSyntheticSecurityTestMarkers(string message) =>
        Assert.False(TelemetryFilter.ShouldSendToServer(message));

    [Fact]
    public void IsTestEnvironment_DetectsXunitRunner() => Assert.True(TelemetryFilter.IsTestEnvironment);

    [Fact]
    public void ShouldSendToServer_FiltersTelemetryRecursionAndAllowsWarnings()
    {
        Assert.False(TelemetryFilter.ShouldSendToServer("[WINDOWS] [WARN] [TELEMETRY] Send failed"));
        Assert.False(TelemetryFilter.ShouldSendToServer("[ERROR] POST api/Vpn/telemetry timed out"));
        Assert.True(TelemetryFilter.ShouldSendToServer("[WINDOWS] [WARN] [OCTOPUS-ROTATE] MidSessionRxStall: trying step 2/4"));
    }

    [Theory]
    [InlineData("[ANDROID] [ERROR] [VPN-ORCHESTRATOR FATAL] Connection pipeline failed: Отсутствует подключение к сети (Wi-Fi или сетевой кабель отключены).")]
    [InlineData("[ANDROID] [ERROR] [VPN-ORCHESTRATOR FATAL] Connection pipeline failed: No network connection (Wi-Fi or network cable disconnected).")]
    [InlineData("[ANDROID] [WARN] Physical network connection lost.")]
    [InlineData("HTTP error: Too many requests, please retry later.")]
    [InlineData("[ANDROID] [ERROR] [VPN-ORCHESTRATOR FATAL] Connection pipeline failed: VPN certificate is missing. Please sign in again.")]
    [InlineData("[ANDROID] [ERROR] [VPN-ORCHESTRATOR FATAL] Connection pipeline failed: Сертификат VPN отсутствует. Авторизуйтесь заново.")]
    [InlineData("[ANDROID] [ERROR] [API DIRECT DPI ERROR] GET 70.34.201.253 (obxodka.one): OperationCanceled (70.34.201.253:443)")]
    [InlineData("[ANDROID] [ERROR] [API DIRECT DPI ERROR] GET 70.34.201.253 (obxodka.one): net_http_ssl_connection_failed")]
    [InlineData("[ANDROID] [ERROR] [TCP FAIL] Socket failed to connect to 70.34.201.253:8443 after 19ms: Network is unreachable")]
    public void ShouldSendToServer_FiltersOfflineAndDirectDpiProbeNoise(string message) =>
        Assert.False(TelemetryFilter.ShouldSendToServer(message));

    [Fact]
    public void ShouldSendToServer_FiltersNestedOfflineAndUnreachableExceptions()
    {
        var physicalOffline = new PhysicalNetworkUnavailableException("Wi-Fi отключен");
        Assert.False(TelemetryFilter.ShouldSendToServer("Pipeline failed", physicalOffline));

        var wrappedUnreachable = new HttpRequestException(
            "Connect failed",
            new SocketException((int)SocketError.NetworkUnreachable));
        Assert.False(TelemetryFilter.ShouldSendToServer("Direct connect failed", wrappedUnreachable));
    }
}
