namespace obxodka.Client.Localization;

//человекочитаемые статусы и локализованные сообщения процесса подключения к vpn для любых интерфейсов (maui, avalonia, cli)
public static class VpnStatusMessages
{
    public static string Disconnected => LocalizationService.Get("Vpn_Disconnected", "Offline");
    public static string Connected => LocalizationService.Get("Vpn_Connected", "Online");
    public static string Protected => LocalizationService.Get("Vpn_Protected", "Protected");
    public static string Connecting => LocalizationService.Get("Vpn_Connecting", "Connecting...");
    public static string Disconnecting => LocalizationService.Get("Vpn_Disconnecting", "Disconnecting...");
    public static string PleaseWait => LocalizationService.Get("Vpn_PleaseWait", "PLEASE WAIT");
    public static string Retry => LocalizationService.Get("Vpn_Retry", "RETRY");
    public static string StartAction => LocalizationService.Get("Vpn_StartAction", "START");
    public static string StopAction => LocalizationService.Get("Vpn_StopAction", "STOP");
    public static string ConnectAction => LocalizationService.Get("Vpn_ConnectAction", "CONNECT");
    public static string DisconnectAction => LocalizationService.Get("Vpn_DisconnectAction", "DISCONNECT");
    public static string IpNotAssigned => LocalizationService.Get("Vpn_IpNotAssigned", "Not assigned");
    public static string IpAcquiring => LocalizationService.Get("Vpn_IpAcquiring", "Acquiring...");
    public static string DefaultConnectionError => LocalizationService.Get("Vpn_DefaultConnectionError", "Connection error");

    public static string CleaningOldSettings => LocalizationService.Get("Vpn_CleaningOldSettings", "Cleaning old network settings...");
    public static string ResolvingFastestNode => LocalizationService.Get("Vpn_ResolvingFastestNode", "Finding fastest node (Happy Eyeballs)...");
    public static string InitializingWintunAdapter => LocalizationService.Get("Vpn_InitializingWintunAdapter", "Initializing Wintun virtual adapter...");
    public static string ApplyingNetworkSettings => LocalizationService.Get("Vpn_ApplyingNetworkSettings", "Applying network settings...");
    public static string CheckingTunnelReadiness => LocalizationService.Get("Vpn_CheckingTunnelReadiness", "Checking tunnel readiness (TX/RX)...");
    public static string CheckingChannelDuplex => LocalizationService.Get("Vpn_CheckingChannelDuplex", "Checking channel (TX and RX)...");

    public static string TxTransmissionFailed =>
        LocalizationService.Get("Vpn_TxTransmissionFailed", "Outbound transmission failed (TX=0). Check socket or local firewall.");

    public static string RedirectingTraffic => LocalizationService.Get("Vpn_RedirectingTraffic", "Routing traffic into the tunnel...");
    public static string EnablingDnsProtection => LocalizationService.Get("Vpn_EnablingDnsProtection", "Enabling DNS leak protection...");
    public static string ProtectedConnectionActive => LocalizationService.Get("Vpn_ProtectedConnectionActive", "Protected connection is active.");
    public static string CheckingInternetAndDns => LocalizationService.Get("Vpn_CheckingInternetAndDns", "Checking internet access and DNS...");

    public static string MainNodeUnavailableDirectly =>
        LocalizationService.Get("Vpn_MainNodeUnavailableDirectly", "Primary node unavailable directly, trying backup routes...");

    public static string DnsFailureDetected =>
        LocalizationService.Get("Vpn_DnsFailureDetected", "System DNS failure detected. Restoring servers automatically...");

    public static string DnsRestoredSuccessfully =>
        LocalizationService.Get("Vpn_DnsRestoredSuccessfully", "System DNS restored successfully (Yandex / Cloudflare).");

    public static string SwitchingToAutonomousDns =>
        LocalizationService.Get("Vpn_SwitchingToAutonomousDns", "Obxodka is switching to autonomous protected DNS.");

    public static string InternetAndDnsHealthy => LocalizationService.Get("Vpn_InternetAndDnsHealthy", "Internet and system DNS are healthy.");
    public static string DisconnectingVpn => LocalizationService.Get("Vpn_DisconnectingVpn", "Disconnecting VPN...");

    public static string RestoringNetworkSettings =>
        LocalizationService.Get("Vpn_RestoringNetworkSettings", "Restoring network settings and DNS...");

    public static string VpnDisconnectedSystem => LocalizationService.Get("Vpn_VpnDisconnectedSystem", "[SYSTEM] VPN disconnected.");

    public static string PacketLossDetected =>
        LocalizationService.Get("Vpn_PacketLossDetected", "[SMART CONNECT] Packet loss detected. Trying to recover route...");

    public static string PacketBlockDetected =>
        LocalizationService.Get("Vpn_PacketBlockDetected", "[SMART CONNECT] Packet transmission block detected. Auto-switching...");

    public static string ConnectionRestored => LocalizationService.Get("Vpn_ConnectionRestored", "[SMART CONNECT] Connection restored!");

    public static string ConnectionRestoredTls =>
        LocalizationService.Get("Vpn_ConnectionRestoredTls", "[SMART CONNECT] Connection restored over TCP/TLS!");

    public static string SwitchedToBackupNodeSuccess =>
        LocalizationService.Get("Vpn_SwitchedToBackupNodeSuccess", "[SMART CONNECT] Successfully switched to the new node!");

    public static string SwitchedToBackupServerSuccess =>
        LocalizationService.Get("Vpn_SwitchedToBackupServerSuccess", "[SMART CONNECT] Successfully switched to the new server!");

    public static string ConnectingViaVoileStream =>
        LocalizationService.Get("Vpn_ConnectingViaVoileStream", "Connecting via multi-beam Voile Stream (direct channel)...");

    public static string ConnectingViaCloudflareShield =>
        LocalizationService.Get("Vpn_ConnectingViaCloudflareShield", "Connecting via Cloudflare Shield (cloud camouflage)...");

    public static string SwitchingToCloudflareShield =>
        LocalizationService.Get("Vpn_SwitchingToCloudflareShield", "[FAILOVER] Direct channel unavailable. Switching to Cloudflare Shield...");

    public static string SwitchingToDirectStream =>
        LocalizationService.Get("Vpn_SwitchingToDirectStream", "[FAILOVER] Cloud shield unavailable. Switching to direct Voile Stream...");

    public static string BuildingRoute(string host) =>
        LocalizationService.Format("Vpn_BuildingRoute", "Building route via {0}...", host);

    public static string DomainRoute(string domain) =>
        LocalizationService.Format("Vpn_DomainRoute", "[DOMAINS] Routing via: {0}", domain);

    public static string ConnectingToNode(string host, int port) =>
        LocalizationService.Format("Vpn_ConnectingToNode", "Connecting to {0}:{1}...", host, port);

    public static string ConnectingToServer(string host, int port) =>
        LocalizationService.Format("Vpn_ConnectingToServer", "Connecting to server {0}:{1}...", host, port);

    public static string ConnectingWithProtocol(string host, int port, string protocolName) =>
        LocalizationService.Format("Vpn_ConnectingWithProtocol", "Connecting to {0}:{1} ({2})...", host, port, protocolName);

    public static string TryingProtocol(string protocolName, int step, int total) =>
        LocalizationService.Format("Vpn_TryingProtocol", "Connecting via {0} ({1}/{2})...", protocolName, step, total);

    public static string RotatingProtocol(string nextProtocol) =>
        LocalizationService.Format("Vpn_RotatingProtocol", "Reconnecting protocol to {0}...", nextProtocol);

    public static string ProtocolUnavailableSwitching(string failedProtocol, string nextProtocol) =>
        LocalizationService.Format("Vpn_ProtocolUnavailableSwitching", "No response from {0} (0 RX). Switching to {1}...", failedProtocol, nextProtocol);

    public static string ProtocolSwitched(string protocolName) =>
        LocalizationService.Format("Vpn_ProtocolSwitched", "Switched to protocol {0}.", protocolName);

    //преобразование внутреннего идентификатора протокола в понятное пользователю название
    public static string FormatProtocolName(string? protocolName, bool isShield = false) =>
        protocolName switch
        {
            "MORPHNET-WS" or "OBXODKA-WS" or "ObxodkaWebSocket" => isShield ? "Cloudflare WS" : "WebSocket",
            "MORPHNET-XHTTP" or "OBXODKA-XHTTP" or "ObxodkaXhttp" => isShield ? "Cloudflare XHTTP" : "Direct XHTTP",
            "MORPHNET-REALITY" or "OBXODKA-REALITY" or "ObxodkaReality" => "Obxodka Reality",
            _ => string.IsNullOrWhiteSpace(protocolName) ? "Obxodka" : protocolName
        };

    public static string IpAssigned(string ip) =>
        LocalizationService.Format("Vpn_IpAssigned", "Assigned IP: {0}", ip);

    public static string InitializingAdapter(string adapterName) =>
        LocalizationService.Format("Vpn_InitializingAdapter", "Initializing adapter ({0})...", adapterName);

    public static string StartingAdapter(string adapterName) =>
        LocalizationService.Format("Vpn_StartingAdapter", "Starting adapter ({0})...", adapterName);

    public static string ReconnectingAttempt(int attempt, int max = 2) =>
        LocalizationService.Format("Vpn_ReconnectingAttempt", "Reconnecting ({0}/{1})...", attempt, max);

    public static string SwitchingToBackupNode(string node) =>
        LocalizationService.Format("Vpn_SwitchingToBackupNode", "[SMART CONNECT] Switching to backup node: {0}...", node);

    public static string SwitchingToBackupServer(string server) =>
        LocalizationService.Format("Vpn_SwitchingToBackupServer", "[SMART CONNECT] Switching to backup server: {0}...", server);

    public static string NodeUnavailableTryingBackup(string node) =>
        LocalizationService.Format("Vpn_NodeUnavailableTryingBackup", "Server {0} is unavailable or has no traffic. Trying backup node...", node);

    public static string ServerUnavailableTryingBackup(string server) =>
        LocalizationService.Format("Vpn_ServerUnavailableTryingBackup", "Server {0} is unavailable or has no traffic. Trying backup server...", server);

    public static string NoIncomingTraffic(int attempt, int max = 2) =>
        LocalizationService.Format("Vpn_NoIncomingTraffic", "No incoming traffic from server (0 RX). Reconnecting ({0}/{1})...", attempt, max);

    public static string RxResponseTimeout(long txBytes) =>
        LocalizationService.Format("Vpn_RxResponseTimeout", "Server does not respond to requests (sent {0} B, received 0 B).", txBytes);

    public static string ThirdPartyVpnWarning(string vpnName) =>
        LocalizationService.Format("Vpn_ThirdPartyVpnWarning", "[WARNING] Active third-party VPN detected: '{0}'. Please turn it off!", vpnName);

    public static string ScanningMtuHole(int maxMtu, int minMtu, int step = 8) =>
        LocalizationService.Format("Vpn_ScanningMtuHole", "Scanning MTU hole ({0} -> {1} B, step {2})...", maxMtu, minMtu, step);

    public static string ProbingMtuHole(int maxMtu, int minMtu, int cycle) =>
        LocalizationService.Format("Vpn_ProbingMtuHole", "Probing MTU hole (pass #{2}: {0} -> {1} B)...", maxMtu, minMtu, cycle);

    public static string ProbingDuplex(int maxMtu, int minMtu, int cycle, long txBytes, long rxBytes) =>
        LocalizationService.Format("Vpn_ProbingDuplex", "Probing MTU (#{2}, {0}->{1} B): TX {3} B, RX {4} B...", maxMtu, minMtu, cycle, txBytes, rxBytes);

    public static string TestingMtuCandidate(int mtu) =>
        LocalizationService.Format("Vpn_TestingMtuCandidate", "Testing MTU: {0} B...", mtu);

    public static string MtuHoleFound(int mtu) =>
        LocalizationService.Format("Vpn_MtuHoleFound", "MTU window found: {0} B", mtu);

    public static string MtuHoleFoundWithPing(int mtu, long rttMs) =>
        LocalizationService.Format("Vpn_MtuHoleFoundWithPing", "MTU window found: {0} B (ping {1} ms)", mtu, rttMs);

    public static string MtuSyncingWithServer(int mtu) =>
        LocalizationService.Format("Vpn_MtuSyncingWithServer", "Syncing MTU with server ({0} B)...", mtu);

    public static string MtuLocked(int mtu) =>
        LocalizationService.Format("Vpn_MtuLocked", "MTU locked: {0} B", mtu);

    public static string PingReceived(long rttMs) =>
        LocalizationService.Format("Vpn_PingReceived", "Ping received (RTT={0} ms)", rttMs);

    public static string DownlinkChecking(long rxBytes) =>
        LocalizationService.Format("Vpn_DownlinkChecking", "Checking server connection (received {0} B)...", rxBytes);

    public static string DownlinkCheckingDuplex(long txBytes, long rxBytes) =>
        LocalizationService.Format("Vpn_DownlinkCheckingDuplex", "Checking channel (sent {0} B, received {1} B)...", txBytes, rxBytes);

    public static string DownlinkVerified(long rxBytes) =>
        LocalizationService.Format("Vpn_DownlinkVerified", "Connection verified (received {0} B)! Activating...", rxBytes);

    public static string ChannelVerifiedDuplex(long txBytes, long rxBytes) =>
        LocalizationService.Format("Vpn_ChannelVerifiedDuplex", "Connection verified (sent {0} B, received {1} B)! Activating...", txBytes, rxBytes);

    public static string ChannelVerifiedSecureDuplex(long txBytes, long rxBytes) =>
        LocalizationService.Format("Vpn_ChannelVerifiedSecureDuplex", "Connection verified (sent {0} B, received {1} B)! Protected connection established.", txBytes, rxBytes);

    public static string DownlinkVerifiedSecure(long rxBytes) =>
        LocalizationService.Format("Vpn_DownlinkVerifiedSecure", "Connection verified (received {0} B)! Protected connection established.", rxBytes);

    public static string ConnectionFailed(string reason) =>
        LocalizationService.Format("Vpn_ConnectionFailed", "Error: {0}", reason);
}
