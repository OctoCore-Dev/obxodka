namespace obxodka.Client.Tests.Protocols;

[Collection("GlobalStaticState")]
[Trait("Category", "Unit")]
[Trait("Category", "Protocols")]
public sealed class ProtocolRotationAndXhttpTests
{
    [Fact]
    public void BuildProtocolRotationRingStartsWithObxodkaRealityThenWsThenXhttp()
    {
        var prevCert = OctopusEngine.DirectOriginCertHash;
        OctopusEngine.ClearByteCappedNodes();
        try
        {
            List<VpnServerDto> servers =
            [
                new(AppConfig.PrimaryDomain, 443, "Cloudflare Shield", true, 5, null, "Cloudflare", "EU", "shield"),
                new(AppConfig.DirectServerIp, 443, "Amsterdam Main", true, 12, "TESTHASH_MAIN==", "Vultr", "NL", "main")
            ];

            var ring = SniEngine.BuildProtocolRotationRing(servers, AppConfig.PrimaryDomain, 443, null, false);

            Assert.True(ring.Count >= 3);
            Assert.Equal(TransportProtocolKind.ObxodkaReality, ring[0].Kind);
            Assert.Equal(AppConfig.DirectServerIp, ring[0].Host);
            Assert.False(ring[0].IsShield);
            Assert.Equal("TESTHASH_MAIN==", OctopusEngine.DirectOriginCertHash);

            var wsIndex = ring.FindIndex(s => s.Kind == TransportProtocolKind.ObxodkaWebSocket);
            var xhttpShieldIndex = ring.FindIndex(s => s.Kind == TransportProtocolKind.ObxodkaXhttp && s.IsShield);

            Assert.True(wsIndex > 0);
            Assert.True(xhttpShieldIndex > wsIndex);
            Assert.DoesNotContain(ring, s => s.Kind == TransportProtocolKind.ObxodkaXhttp && !s.IsShield && s.Port == 443);
        }
        finally
        {
            OctopusEngine.DirectOriginCertHash = prevCert;
            OctopusEngine.ClearByteCappedNodes();
        }
    }

    [Fact]
    public void BuildProtocolRotationRingMovesByteCappedDirectNodeAfterCloudflare()
    {
        OctopusEngine.ClearByteCappedNodes();
        try
        {
            OctopusEngine.MarkNodeByteCapped(AppConfig.DirectServerIp);
            List<VpnServerDto> servers =
            [
                new(AppConfig.DirectServerIp, 443, "Amsterdam Main", true, 12, "HASH==", "Vultr", "NL", "main"),
                new(AppConfig.PrimaryDomain, 443, "Shield", true, 5, null, "Cloudflare", "EU", "shield")
            ];

            var ring = SniEngine.BuildProtocolRotationRing(servers, AppConfig.DirectServerIp, 443, null, false);

            var wsIdx = ring.FindIndex(s => s.Kind == TransportProtocolKind.ObxodkaWebSocket && s.IsShield);
            var xhttpIdx = ring.FindIndex(s => s.Kind == TransportProtocolKind.ObxodkaXhttp && s.IsShield);
            Assert.Equal(0, wsIdx);
            Assert.True(xhttpIdx > wsIdx);
            Assert.Equal(TransportProtocolKind.ObxodkaReality, ring[^1].Kind);
        }
        finally
        {
            OctopusEngine.ClearByteCappedNodes();
        }
    }

    [Fact]
    public void EdgeEndpointHealthFilterAndRotateMovesUnhealthyIpToEnd()
    {
        EdgeEndpointHealth.ClearAll();
        try
        {
            var badIp = IPAddress.Parse("188.114.96.1");
            var goodIp1 = IPAddress.Parse("104.21.48.10");
            var goodIp2 = IPAddress.Parse("172.67.150.20");
            EdgeEndpointHealth.MarkUnhealthy(badIp.ToString(), 60);

            var rotated = EdgeEndpointHealth.FilterAndRotate([badIp, goodIp1, goodIp2]);

            Assert.Equal(3, rotated.Length);
            Assert.Equal(badIp, rotated[^1]);
            Assert.NotEqual(badIp, rotated[0]);
            Assert.True(EdgeEndpointHealth.IsUnhealthy(badIp.ToString()));
        }
        finally
        {
            EdgeEndpointHealth.ClearAll();
        }
    }

    [Fact]
    public void EdgeEndpointHealth_PenalizeSubnetMarksSiblingInSameSlash24Unhealthy()
    {
        EdgeEndpointHealth.ClearAll();
        try
        {
            EdgeEndpointHealth.MarkUnhealthy("104.18.32.7", 60, penalizeSubnet: true);
            Assert.True(EdgeEndpointHealth.IsUnhealthy("104.18.32.7"));
            Assert.True(EdgeEndpointHealth.IsUnhealthy("104.18.32.99"));
            Assert.False(EdgeEndpointHealth.IsUnhealthy("104.18.33.7"));
        }
        finally
        {
            EdgeEndpointHealth.ClearAll();
        }
    }

    [Fact]
    public void SniEngine_ManualWsAndXhttpRingsExposeMultipleDistinctCdnSteps()
    {
        List<VpnServerDto> servers =
        [
            new(AppConfig.PrimaryDomain, 443, "Shield", true, 5, null, "Cloudflare", "SE", "shield",
                ["static-edge-i7v3stm7.gcorecdn.com", "cdn-assets.octocore.dev", AppConfig.PrimaryDomain])
        ];

        var wsRing = SniEngine.BuildProtocolRotationRing(servers, AppConfig.PrimaryDomain, 443, null, true, "OBXODKA-WS");
        Assert.True(wsRing.Count >= 2);
        Assert.All(wsRing, s => Assert.Equal(TransportProtocolKind.ObxodkaWebSocket, s.Kind));

        var xhttpRing = SniEngine.BuildProtocolRotationRing(servers, AppConfig.PrimaryDomain, 443, null, true, "OBXODKA-XHTTP");
        Assert.True(xhttpRing.Count >= 2);
        Assert.All(xhttpRing, s => Assert.Equal(TransportProtocolKind.ObxodkaXhttp, s.Kind));
    }

    [Fact]
    public void ProtocolPipelineRegistryResolvesBuiltInsAndCustomFactories()
    {
        Assert.True(ProtocolPipelineRegistry.TryGetFactory(TransportProtocolKind.ObxodkaReality, out var realityFactory));
        Assert.Equal("OBXODKA-REALITY", realityFactory.DisplayName);

        Assert.True(ProtocolPipelineRegistry.TryGetFactory(TransportProtocolKind.ObxodkaWebSocket, out var wsFactory));
        Assert.Equal("OBXODKA-WS", wsFactory.DisplayName);

        Assert.True(ProtocolPipelineRegistry.TryGetFactory(TransportProtocolKind.ObxodkaXhttp, out var xhttpFactory));
        Assert.Equal("OBXODKA-XHTTP", xhttpFactory.DisplayName);

        using var xhttp = Assert.IsType<ObxodkaXhttpTransport>(
            ProtocolPipelineRegistry.CreateTransport(new ProtocolRouteStep(
                TransportProtocolKind.ObxodkaXhttp,
                AppConfig.PrimaryDomain,
                443,
                AppConfig.PrimaryDomain,
                true,
                true)));
        Assert.Equal("OBXODKA-XHTTP", xhttp.ProtocolName);
        Assert.False(xhttp.IsConnected);
        Assert.Null(xhttp.RemoteConnectedEndpointIp);

        var customKind = (TransportProtocolKind)99;
        var customFactory = new StubProtocolFactory(customKind, "OBXODKA-FUTURE");
        ProtocolPipelineRegistry.RegisterFactory(customFactory);
        try
        {
            Assert.True(ProtocolPipelineRegistry.TryGetFactory(customKind, out var resolved));
            Assert.Equal("OBXODKA-FUTURE", resolved.DisplayName);
        }
        finally
        {
            _ = ProtocolPipelineRegistry.UnregisterFactory(customKind);
        }
    }

    [Fact]
    public void TransportFrameControlMapperClassifiesAllControlAndDataFrames()
    {
        byte[] mtuPkt = [0xCC, 0xDD, 0x05, 0x00];
        Assert.Equal(ObxodkaFraming.CmdMtuSync,
            TransportFrameControlMapper.ClassifyOutgoingPacket(mtuPkt, mtuPkt.Length, out var off1, out var len1));
        Assert.Equal(2, off1);
        Assert.Equal(2, len1);

        byte[] burstPkt = [0xEE, 0x77];
        Assert.Equal(ObxodkaFraming.CmdMtuBurstRequest,
            TransportFrameControlMapper.ClassifyOutgoingPacket(burstPkt, burstPkt.Length, out _, out var len2));
        Assert.Equal(0, len2);

        byte[] pongPkt = [0xEE, 0x88, 1, 2, 3, 4];
        Assert.Equal(ObxodkaFraming.CmdPong,
            TransportFrameControlMapper.ClassifyOutgoingPacket(pongPkt, pongPkt.Length, out var off3, out var len3));
        Assert.Equal(2, off3);
        Assert.Equal(4, len3);

        byte[] disconnectPkt = [0xEE, 0x99];
        Assert.Equal(ObxodkaFraming.CmdDisconnect,
            TransportFrameControlMapper.ClassifyOutgoingPacket(disconnectPkt, disconnectPkt.Length, out _, out _));

        byte[] pingMarkerPkt = [0xAA, 0xBB, 1, 2, 3, 4, 5, 6, 7, 8];
        Assert.Equal(ObxodkaFraming.CmdPing,
            TransportFrameControlMapper.ClassifyOutgoingPacket(pingMarkerPkt, pingMarkerPkt.Length, out var off5, out var len5));
        Assert.Equal(2, off5);
        Assert.Equal(8, len5);

        var rawData = new byte[64];
        rawData[0] = 0x45;
        Assert.Equal(ObxodkaFraming.CmdData,
            TransportFrameControlMapper.ClassifyOutgoingPacket(rawData, rawData.Length, out var off6, out var len6));
        Assert.Equal(0, off6);
        Assert.Equal(64, len6);
    }

    [Fact]
    public void SniEngineBuildXhttpCandidatesFollowPriorityRules()
    {
        var xhttpCandidates = SniEngine.BuildXhttpCandidates(AppConfig.PrimaryDomain, 443, null);
        Assert.NotEmpty(xhttpCandidates);
        Assert.False(SniEngine.IsExternalCdnHost(xhttpCandidates[0].ServerHost));
        Assert.Contains(xhttpCandidates, c => c.ServerHost.Contains("octocore.dev", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(xhttpCandidates, c => SniEngine.IsExternalCdnHost(c.ServerHost));
        Assert.DoesNotContain(xhttpCandidates, c => SniEngine.IsExternalCdnHost(c.ServerHost) && c.Port is 8443 or 2053);
        Assert.Contains(xhttpCandidates, c => !SniEngine.IsExternalCdnHost(c.ServerHost) && c.Port == 8443);
        Assert.Contains(xhttpCandidates, c => !SniEngine.IsExternalCdnHost(c.ServerHost) && c.Port == 2053);

        var wsCandidates = SniEngine.BuildWebSocketCandidates(AppConfig.PrimaryDomain, 443, null);
        Assert.DoesNotContain(wsCandidates, c => SniEngine.IsExternalCdnHost(c.ServerHost) && c.Port is 8443 or 2053);
    }

    [Fact]
    public void VpnStatusMessagesFormatsProtocolRotationStatuses()
    {
        Assert.Equal("Obxodka Reality", VpnStatusMessages.FormatProtocolName("OBXODKA-REALITY"));
        Assert.Equal("Cloudflare WS", VpnStatusMessages.FormatProtocolName("OBXODKA-WS", true));
        Assert.Equal("Cloudflare XHTTP", VpnStatusMessages.FormatProtocolName("OBXODKA-XHTTP", true));
        Assert.Equal("Direct XHTTP", VpnStatusMessages.FormatProtocolName("OBXODKA-XHTTP"));
        Assert.Contains("Cloudflare WS", VpnStatusMessages.TryingProtocol("Cloudflare WS", 2, 4), StringComparison.Ordinal);
        Assert.Contains("Cloudflare XHTTP", VpnStatusMessages.ProtocolUnavailableSwitching("Obxodka Reality", "Cloudflare XHTTP"),
            StringComparison.Ordinal);
        Assert.Contains("Direct XHTTP", VpnStatusMessages.RotatingProtocol("Direct XHTTP"), StringComparison.Ordinal);
        Assert.Contains("Cloudflare WS", VpnStatusMessages.ProtocolSwitched("Cloudflare WS"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("OBXODKA-WS", "WS")]
    [InlineData("OBXODKA-XHTTP", "XHTTP")]
    [InlineData("OBXODKA-REALITY", "REALITY")]
    [InlineData("AUTO", "REALITY")]
    public void ProtocolPipelineRegistryResolveActiveTagExhaustivelyFormatsProtocols(string protocolName, string expected)
    {
        var formatted = ProtocolPipelineRegistry.ResolveActiveTag(protocolName) switch
        {
            WebSocketTransportTag => "WS",
            XhttpTransportTag => "XHTTP",
            RealityTransportTag => "REALITY"
        };

        Assert.Equal(expected, formatted);
    }

    [Fact]
    public void SniEngine_DetectsExternalGcoreCdnAndPrioritizesOverCloudflare()
    {
        Assert.True(SniEngine.IsExternalCdnHost("static-edge-i7v3stm7.gcorecdn.com"));
        Assert.False(SniEngine.IsExternalCdnHost(AppConfig.PrimaryDomain));

        var strategy = SniEngine.ResolveTransportStrategy("static-edge-i7v3stm7.gcorecdn.com", "static-edge-i7v3stm7.gcorecdn.com", false);
        Assert.True(strategy.UseWebSocket);
        Assert.True(strategy.ClearDynamicPinning);
        Assert.Equal("static-edge-i7v3stm7.gcorecdn.com", strategy.EffectiveSni);

        var ring = SniEngine.BuildProtocolRotationRing(
            [
                new(AppConfig.PrimaryDomain, 443, "Shield", true, 5, null, "Cloudflare", "SE", "shield",
                    ["static-edge-i7v3stm7.gcorecdn.com", "media-sync-i7v3stm7.gcorecdn.com", AppConfig.PrimaryDomain])
            ],
            AppConfig.PrimaryDomain,
            443,
            null,
            true);

        var xhttpStep = ring.First(s => s.Kind == TransportProtocolKind.ObxodkaXhttp && s.IsShield);
        Assert.False(SniEngine.IsExternalCdnHost(xhttpStep.Host));
        Assert.Contains(ring, s => s.Kind == TransportProtocolKind.ObxodkaXhttp && SniEngine.IsExternalCdnHost(s.Host));
    }

    private sealed class StubProtocolFactory(TransportProtocolKind kind, string displayName) : ITransportProtocolFactory
    {
        public TransportProtocolKind Kind { get; } = kind;
        public string DisplayName { get; } = displayName;

        public IVpnTransport CreateTransport(ProtocolRouteStep step, string? preferredAssignedIp) =>
            new ObxodkaXhttpTransport(step.Port, step.TargetSni, preferredAssignedIp);
    }
}
