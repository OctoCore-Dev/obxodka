using System.Security.Principal;
using obxodka.Avalonia.Services;
using obxodka.Platforms.Linux.Daemon;

namespace obxodka.Avalonia.ViewModels;

//элемент списка серверов с живым пингом
public sealed partial class ServerListItem : ObservableObject
{
    public ServerListItem(VpnServerDto dto)
    {
        Dto = dto;
        _location = ServerLocationFormatter.Format(dto);
        Provider = string.IsNullOrWhiteSpace(dto.Provider) ? "Octopus" : dto.Provider;
        Endpoint = $"{dto.Ip}:{dto.Port}";
        IsOnline = dto.IsOnline;
        PingText = dto.IsOnline ? "-- ms" : "offline";
    }

    public VpnServerDto Dto { get; }
    public string Provider { get; }
    public string Endpoint { get; }
    public bool IsOnline { get; }

    [ObservableProperty]
    private string _location;

    [ObservableProperty]
    private int? _pingMs;

    [ObservableProperty]
    private string _pingText;

    [ObservableProperty]
    private bool _isSelected;

    //обновляет локализованное отображение локации сервера при смене языка интерфейса
    public void RefreshLocalization() =>
        Location = ServerLocationFormatter.Format(Dto);
}

//единая viewmodel десктопного клиента avalonia на реальном ядре obxodka.Client
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly HttpMessageHandler _httpHandler;
    private readonly HttpClient _httpClient;
    private readonly ApiService _apiService;
    private readonly ITunnelPlatformAdapter? _platformAdapter;
    private readonly IDisposable? _platformAdapterDisposable;
    private readonly VpnSessionOrchestrator? _orchestrator;
    private readonly ObxodkaDaemonClient? _daemonClient;
    private CancellationTokenSource? _daemonPollCts;

    private DateTimeOffset? _connectedAtUtc;
    private long _lastBalanceSeconds;
    private List<VpnServerDto> _rawServers = [];
    private List<DeviceItem> _rawDevices = [];
    private bool _isLoadingSettings;
    private bool _hasRunDiagnostics;
    private bool _disposed;

    //событие нового замера скорости для векторного графика без таймеров
    public event Action<long, long>? TrafficSampleReceived;

    public MainViewModel()
    {
        _httpHandler = ApiService.CreateDefaultHandler();
        _httpClient = new HttpClient(_httpHandler, disposeHandler: false)
        {
            Timeout = TimeSpan.FromSeconds(30),
            DefaultRequestVersion = new Version(1, 1),
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        _apiService = new ApiService(_httpClient);

        if (OperatingSystem.IsLinux())
        {
            _daemonClient = new ObxodkaDaemonClient();
            var linux = new LinuxVpnService();
            _platformAdapter = linux;
            _platformAdapterDisposable = linux;
        }
        else if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
        {
            WindowsVpnService.SyncSplitTunnelPolicy = SyncWindowsSplitPolicy;
            var win = new WindowsVpnService();
            _platformAdapter = win;
            _platformAdapterDisposable = win;
        }

        if (_platformAdapter is not null)
        {
            _orchestrator = new VpnSessionOrchestrator(_platformAdapter, hookProcessExit: false);
            _orchestrator.OnStateChanged += HandleOrchestratorStateChanged;
            _orchestrator.OnTrafficUpdated += OnVpnTrafficUpdated;
            _orchestrator.OnLogUpdated += OnVpnLogUpdated;
            _orchestrator.OnErrorOccurred += OnVpnErrorOccurred;
            _orchestrator.OnForceLogoutRequested += OnVpnForceLogout;
        }

        AppVersionText = $"v{typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "6.2.6"}";
        PlatformBadgeText = OperatingSystem.IsLinux() ? "Linux TUN (/dev/net/tun)" : "Windows Wintun";
        LanguageOptions = LocalizationService.SupportedLanguages;
        _selectedLanguageOption = FindLanguageOption(LocalizationService.CurrentLanguageCode);
        ProtocolOptions = [];
        RebuildProtocolOptions();
        LoadSettingsFromPreferences();
        LoadSplitRulesFromDisk();
        LocalizationService.LanguageChanged += OnLanguageChanged;
        RefreshDynamicLocalization();
    }

    //навигация и состояние сайдбара
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVpnTab))]
    [NotifyPropertyChangedFor(nameof(IsProfileTab))]
    [NotifyPropertyChangedFor(nameof(IsDevicesTab))]
    [NotifyPropertyChangedFor(nameof(IsSettingsTab))]
    [NotifyPropertyChangedFor(nameof(IsSplitTab))]
    private string _activeTab = "vpn";

    [ObservableProperty]
    private bool _isLoggedIn;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SidebarWidth))]
    private bool _isSidebarExpanded = true;

    public double SidebarWidth => IsSidebarExpanded ? 212 : 76;
    public bool IsVpnTab => ActiveTab == "vpn";
    public bool IsProfileTab => ActiveTab == "profile";
    public bool IsDevicesTab => ActiveTab == "devices";
    public bool IsSettingsTab => ActiveTab == "settings";
    public bool IsSplitTab => ActiveTab == "split";

    public string AppVersionText { get; }
    public string PlatformBadgeText { get; }

    //состояние авторизации
    [ObservableProperty]
    private string _authEmail = string.Empty;

    [ObservableProperty]
    private string _authCode = string.Empty;

    [ObservableProperty]
    private bool _isAuthCodeSent;

    [ObservableProperty]
    private bool _isAuthBusy;

    [ObservableProperty]
    private string _authStatusMessage = string.Empty;

    //состояние профиля (только баланс времени, без подписок)
    [ObservableProperty]
    private string _userEmail = "—";

    [ObservableProperty]
    private string _balanceHoursText = LocalizationService.Format("UiAv_BalanceHoursFmt", "{0:F1} h", 0.0);

    [ObservableProperty]
    private string _balanceDaysText = LocalizationService.Format("UiAv_BalanceDaysFmt", "{0} d {1} h", 0, 0);

    [ObservableProperty]
    private string _referralCode = "—";

    //состояние vpn туннеля
    [ObservableProperty]
    private AppVpnState _vpnState = AppVpnState.Disconnected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeNetworkSettings))]
    private bool _isConnected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeNetworkSettings))]
    private bool _isConnecting;

    public bool CanChangeNetworkSettings => !IsConnected && !IsConnecting;

    public IReadOnlyList<LanguageOption> LanguageOptions { get; }

    [ObservableProperty]
    private LanguageOption _selectedLanguageOption;

    public ObservableCollection<ProtocolOptionItem> ProtocolOptions { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedProtocolDescription))]
    private ProtocolOptionItem? _selectedProtocolOption;

    public string SelectedProtocolDescription =>
        SelectedProtocolOption?.Description ?? LocalizationService.Get("UiAv_AutoRecommendedDesc", "Smart selection and instant transport rotation during blocks");

    [ObservableProperty]
    private string _vpnStatusText = VpnStatusMessages.Disconnected;

    [ObservableProperty]
    private string _connectButtonText = VpnStatusMessages.StartAction;

    [ObservableProperty]
    private IBrush _statusAccentBrush = new SolidColorBrush(Color.Parse("#60CDFF"));

    [ObservableProperty]
    private IBrush _connectRingBrush = new SolidColorBrush(Color.Parse("#0078D4"));

    [ObservableProperty]
    private IBrush _connectOuterRingBrush = new SolidColorBrush(Color.Parse("#4060CDFF"));

    [ObservableProperty]
    private IBrush _connectMiddleRingBrush = new SolidColorBrush(Color.Parse("#2660CDFF"));

    [ObservableProperty]
    private string _assignedIpText = VpnStatusMessages.IpNotAssigned;

    [ObservableProperty]
    private string _activeProtocolText = "AUTO";

    [ObservableProperty]
    private string _activeMtuText = "1420 B";

    [ObservableProperty]
    private string _nodeHostText = LocalizationService.Get("UiDlg_NoConnection", "Not connected");

    [ObservableProperty]
    private string _nodeEndpointShortText = LocalizationService.Get("UiDlg_NoConnection", "Not connected");

    [ObservableProperty]
    private string _selectedServerLocationText = LocalizationService.Get("UiAv_SelectServerEllipsis", "Select server...");

    [ObservableProperty]
    private string _selectedServerProviderText = "Octopus";

    [ObservableProperty]
    private string _activePingText = "-- ms";

    [ObservableProperty]
    private string _downloadSpeedText = "0 B/s";

    [ObservableProperty]
    private string _uploadSpeedText = "0 B/s";

    [ObservableProperty]
    private string _totalTrafficText = "↓ 0 B  ·  ↑ 0 B";

    [ObservableProperty]
    private string _totalTrafficShortText = "0 B";

    [ObservableProperty]
    private string _uptimeText = "00:00:00";

    [ObservableProperty]
    private bool _isServerPickerOpen;

    [ObservableProperty]
    private ServerListItem? _selectedServer;

    public ObservableCollection<ServerListItem> Servers { get; } = [];
    public ObservableCollection<DeviceListItem> Devices { get; } = [];
    public ObservableCollection<string> SplitRules { get; } = [];
    public ObservableCollection<string> SessionLogs { get; } = [];

    [ObservableProperty]
    private string _newSplitRuleInput = string.Empty;

    //уведомления и ошибки
    [ObservableProperty]
    private string _bannerMessage = string.Empty;

    [ObservableProperty]
    private bool _isBannerVisible;

    [ObservableProperty]
    private bool _isBannerError;

    [ObservableProperty]
    private bool _isPrivilegeActionVisible;

    [ObservableProperty]
    private bool _isGrantingPrivileges;

    //настройки туннеля (ssot в PlatformServices.Preferences)
    [ObservableProperty]
    private bool _killSwitchEnabled;

    [ObservableProperty]
    private bool _autoReconnectEnabled;

    [ObservableProperty]
    private bool _adBlockDnsEnabled;

    [ObservableProperty]
    private bool _blockIpv6Enabled;

    [ObservableProperty]
    private bool _forceWebSocketEnabled;

    [ObservableProperty]
    private bool _telemetryEnabled;

    [ObservableProperty]
    private string _diagSummary = LocalizationService.Get("UiAv_DiagInitialHint", "Click \"Run diagnostics\" to check privileges, DNS, and API.");

    partial void OnSelectedLanguageOptionChanged(LanguageOption value)
    {
        if (_isLoadingSettings || value is null)
        {
            return;
        }

        _ = LocalizationService.SetLanguage(value.Code);
    }

    [ObservableProperty]
    private bool _isDiagBusy;

    partial void OnKillSwitchEnabledChanged(bool value)
    {
        if (!_isLoadingSettings)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.KillSwitch, value);
        }
    }

    partial void OnAutoReconnectEnabledChanged(bool value)
    {
        if (!_isLoadingSettings)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.AutoReconnect, value);
        }
    }

    partial void OnAdBlockDnsEnabledChanged(bool value)
    {
        if (!_isLoadingSettings)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.UseAdblockDns, value);
        }
    }

    partial void OnBlockIpv6EnabledChanged(bool value)
    {
        if (!_isLoadingSettings)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.BlockIpv6, value);
        }
    }

    partial void OnSelectedProtocolOptionChanged(ProtocolOptionItem? value)
    {
        if (_isLoadingSettings || value is null)
        {
            return;
        }

        var normalized = ProtocolPipelineRegistry.SetPreferredProtocol(value.Id);
        _isLoadingSettings = true;
        try
        {
            ForceWebSocketEnabled = string.Equals(normalized, "OBXODKA-WS", StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            _isLoadingSettings = false;
        }
    }

    partial void OnForceWebSocketEnabledChanged(bool value)
    {
        if (_isLoadingSettings)
        {
            return;
        }

        var normalized = ProtocolPipelineRegistry.SetPreferredProtocol(value ? "OBXODKA-WS" : ProtocolPipelineRegistry.AutoProtocolId);
        _isLoadingSettings = true;
        try
        {
            SelectedProtocolOption = FindProtocolOption(normalized);
        }
        finally
        {
            _isLoadingSettings = false;
        }
    }

    partial void OnTelemetryEnabledChanged(bool value)
    {
        if (!_isLoadingSettings)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.UseTelemetry, value);
        }
    }

    //начальная загрузка сессии, серверов и профиля
    public async Task InitializeAsync()
    {
        var session = await AuthManager.LoadSessionAsync().ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            IsLoggedIn = session.IsLoggedIn;
            UserEmail = string.IsNullOrWhiteSpace(session.Email) ? "—" : session.Email;
            UpdateBalanceDisplay(session.BalanceSeconds);
        });

        if (session.IsLoggedIn)
        {
            await RefreshAccountDataAsync().ConfigureAwait(false);
        }
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private void SelectTab(string tab)
    {
        ActiveTab = tab;
        if (tab == "devices" && Devices.Count == 0 && IsLoggedIn)
        {
            _ = RefreshDevicesAsync();
        }
    }

    [RelayCommand]
    private void ToggleServerPicker() => IsServerPickerOpen = !IsServerPickerOpen;

    [RelayCommand]
    private void CloseBanner()
    {
        IsBannerVisible = false;
        IsPrivilegeActionVisible = false;
    }

    [RelayCommand]
    private async Task GrantLinuxPrivilegesAsync()
    {
        if (!OperatingSystem.IsLinux() || IsGrantingPrivileges || _daemonClient is null)
        {
            return;
        }

        IsGrantingPrivileges = true;
        try
        {
            var (daemonOk, daemonErr) = await LinuxPrivilegeHelper.StartDaemonWithPolkitAsync(_daemonClient).ConfigureAwait(false);
            if (daemonOk)
            {
                await Dispatcher.UIThread.InvokeAsync(CloseBanner);
                await ToggleVpnViaDaemonAsync().ConfigureAwait(false);
                return;
            }

            ShowBanner(daemonErr ?? "Не удалось запустить сервис obxodkad.", isError: true, showPrivilegeAction: true);
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(() => IsGrantingPrivileges = false);
        }
    }

    [RelayCommand]
    private void ChooseServer(ServerListItem item)
    {
        foreach (var s in Servers)
        {
            s.IsSelected = ReferenceEquals(s, item);
        }

        SelectedServer = item;
        SelectedServerLocationText = item.Location;
        SelectedServerProviderText = item.Provider;
        NodeHostText = $"{item.Location} ({item.Endpoint})";
        NodeEndpointShortText = item.Endpoint;
        ActivePingText = item.PingText;
        IsServerPickerOpen = false;
    }

    //запрос кода авторизации на почту
    [RelayCommand]
    private async Task RequestAuthCodeAsync()
    {
        var email = AuthEmail.Trim();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            AuthStatusMessage = LocalizationService.Get("UiAv_AuthEnterEmail", "Please enter a valid email address.");
            return;
        }

        IsAuthBusy = true;
        AuthStatusMessage = LocalizationService.Get("UiAv_AuthSendingCode", "Sending verification code...");
        try
        {
            var (ok, err) = await _apiService.RequestCodeAsync(new EmailAuthRequest(email)).ConfigureAwait(false);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (ok)
                {
                    IsAuthCodeSent = true;
                    AuthStatusMessage = LocalizationService.Format("UiAv_AuthCodeSentFmt", "Code sent to {0}. Check your email.", email);
                }
                else
                {
                    AuthStatusMessage = err ?? LocalizationService.Get("UiAv_AuthSendFailed", "Failed to send code.");
                }
            });
        }
        finally
        {
            _ = await Dispatcher.UIThread.InvokeAsync(() => IsAuthBusy = false);
        }
    }

    //подтверждение кода и вход в аккаунт
    [RelayCommand]
    private async Task VerifyAuthCodeAsync()
    {
        var email = AuthEmail.Trim();
        var code = AuthCode.Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            AuthStatusMessage = LocalizationService.Get("UiAv_AuthEnterCode", "Enter the code from the email.");
            return;
        }

        IsAuthBusy = true;
        AuthStatusMessage = LocalizationService.Get("UiAv_AuthVerifyingCode", "Verifying code...");
        try
        {
            var req = new EmailVerifyRequest(email, code, PlatformServices.DeviceInfo.DeviceId, PlatformServices.DeviceInfo.Name);
            var (ok, data, err) = await _apiService.VerifyCodeAsync(req).ConfigureAwait(false);
            if (!ok || data is null)
            {
                _ = await Dispatcher.UIThread.InvokeAsync(() =>
                    AuthStatusMessage = err ?? LocalizationService.Get("UiAv_AuthInvalidCode", "Invalid verification code."));
                return;
            }

            var session = new UserSession
            {
                Email = string.IsNullOrWhiteSpace(data.Email) ? email : data.Email,
                IsLoggedIn = true,
                JwtToken = data.Token,
                VpnConfig = data.VpnConfig,
                BalanceSeconds = data.BalanceSeconds
            };
            await AuthManager.SaveSessionAsync(session).ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                IsLoggedIn = true;
                UserEmail = session.Email;
                UpdateBalanceDisplay(session.BalanceSeconds);
                AuthCode = string.Empty;
                IsAuthCodeSent = false;
                AuthStatusMessage = string.Empty;
                ActiveTab = "vpn";
            });

            await RefreshAccountDataAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = await Dispatcher.UIThread.InvokeAsync(() => IsAuthBusy = false);
        }
    }

    [RelayCommand]
    private void ResetAuthStep()
    {
        IsAuthCodeSent = false;
        AuthCode = string.Empty;
        AuthStatusMessage = string.Empty;
    }

    //подключение или отключение vpn через реальный VpnSessionOrchestrator
    [RelayCommand]
    private async Task ToggleVpnAsync()
    {
        try
        {
            if (OperatingSystem.IsLinux() && _daemonClient is not null)
            {
                var ping = await _daemonClient.PingAsync().ConfigureAwait(false);
                if (ping is { Ok: true, HasNetAdmin: true })
                {
                    await ToggleVpnViaDaemonAsync().ConfigureAwait(false);
                    return;
                }

                // если obxodkad есть в поставке, не пытаемся запускать ip через in-process setcap (у дочернего ip нет CapEff)
                if (LinuxPrivilegeHelper.FindDaemonBinary() is not null && LinuxTunNative.GetEuid() != 0)
                {
                    ShowBanner(
                        "Для настройки TUN и маршрутов требуется запустить фоновый сервис obxodkad (один раз через окно пароля).",
                        isError: true,
                        showPrivilegeAction: true);
                    return;
                }
            }

        if (_orchestrator is null || _platformAdapter is null)
        {
            ShowBanner(LocalizationService.Get("UiAv_TunNotSupported", "Current OS does not support TUN connection."), isError: true);
            return;
        }

        if (VpnState is AppVpnState.Connected or AppVpnState.Connecting or AppVpnState.Reconnecting)
        {
            await _orchestrator.StopVpnAsync().ConfigureAwait(false);
            return;
        }

        var (hasPriv, privMsg) = CheckTunnelPrivileges();
        if (!hasPriv)
        {
            ShowBanner(privMsg, isError: true, showPrivilegeAction: OperatingSystem.IsLinux());
            return;
        }

        if (SelectedServer is null)
        {
            await RefreshServersAsync().ConfigureAwait(false);
            if (SelectedServer is null)
            {
                ShowBanner(LocalizationService.Get("UiAv_NoServers", "No servers available. Check your internet connection."), isError: true);
                return;
            }
        }

        var preflight = await _platformAdapter.RunNetworkPreflightAsync().ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(preflight))
        {
            ShowBanner(preflight, isError: true);
            return;
        }

        var conflict = _platformAdapter.DetectConflictingVpn();
        if (!string.IsNullOrWhiteSpace(conflict))
        {
            ShowBanner(LocalizationService.Format("UiAv_ThirdPartyVpnWarn", "Warning: third-party VPN detected ({0}).", conflict), isError: false);
        }

        var target = SelectedServer.Dto;
        var fallbacks = _rawServers.Where(s => s.Ip != target.Ip).ToList();
        await _orchestrator.StartVpnAsync(target.Ip, target.Port, fallbacks).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowBanner($"Ошибка запуска VPN: {ex.Message}", isError: true);
        }
    }

    //обновление серверов с параллельным tcp-пингом
    [RelayCommand]
    private async Task RefreshServersAsync()
    {
        var (ok, servers, err) = await _apiService.GetServersAsync().ConfigureAwait(false);
        if (!ok || servers is null || servers.Count == 0)
        {
            ShowBanner(
                LocalizationService.Format("UiAv_LoadServersFailed", "Failed to load servers: {0}",
                    err ?? LocalizationService.Get("UiAv_ListEmpty", "list is empty")),
                isError: true);
            return;
        }

        _rawServers = servers;
        var pings = await Task.WhenAll(servers.Select(s => MeasureTcpPingMsAsync(s.Ip, s.Port))).ConfigureAwait(false);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            var prevIp = SelectedServer?.Dto.Ip;
            Servers.Clear();
            ServerListItem? chosen = null;

            for (var i = 0; i < servers.Count; i++)
            {
                var item = new ServerListItem(servers[i])
                {
                    PingMs = pings[i],
                    PingText = pings[i] is { } ms ? $"{ms} ms" : "timeout"
                };

                if (prevIp is not null && string.Equals(servers[i].Ip, prevIp, StringComparison.OrdinalIgnoreCase))
                {
                    chosen = item;
                }

                Servers.Add(item);
            }

            chosen ??= Servers.FirstOrDefault(static s => s.IsOnline) ?? Servers.FirstOrDefault();
            if (chosen is not null)
            {
                ChooseServer(chosen);
            }
        });
    }

    //обновление списка устройств аккаунта
    [RelayCommand]
    private async Task RefreshDevicesAsync()
    {
        var (ok, list, err) = await _apiService.GetDevicesAsync().ConfigureAwait(false);
        if (!ok || list is null)
        {
            ShowBanner(
                LocalizationService.Format("UiAv_LoadDevicesFailed", "Failed to load devices: {0}",
                    err ?? LocalizationService.Get("UiAv_NetErrorShort", "network error")),
                isError: true);
            return;
        }

        _rawDevices = list;
        await Dispatcher.UIThread.InvokeAsync(RebuildDevicesList);
    }

    [RelayCommand]
    private async Task RemoveDeviceAsync(DeviceListItem device)
    {
        if (string.IsNullOrWhiteSpace(device.Model.Hwid))
        {
            return;
        }

        var (ok, err) = await _apiService.RemoveDeviceAsync(device.Model.Hwid).ConfigureAwait(false);
        if (!ok)
        {
            ShowBanner(
                LocalizationService.Format("UiAv_DeleteDeviceFailed", "Failed to remove device: {0}",
                    err ?? LocalizationService.Get("UiAv_ErrorShort", "error")),
                isError: true);
            return;
        }

        _rawDevices.RemoveAll(d => string.Equals(d.Hwid, device.Model.Hwid, StringComparison.OrdinalIgnoreCase));
        _ = await Dispatcher.UIThread.InvokeAsync(() => Devices.Remove(device));
        ShowBanner(LocalizationService.Get("UiAv_DeviceRemoved", "Device removed from account."), isError: false);
    }

    [RelayCommand]
    private void AddSplitRule()
    {
        var entry = NewSplitRuleInput.Trim();
        if (string.IsNullOrWhiteSpace(entry))
        {
            return;
        }

        if (!SplitRules.Contains(entry, StringComparer.OrdinalIgnoreCase))
        {
            SplitRules.Add(entry);
            SaveSplitRulesToDisk();
        }

        NewSplitRuleInput = string.Empty;
    }

    [RelayCommand]
    private void RemoveSplitRule(string rule)
    {
        if (SplitRules.Remove(rule))
        {
            SaveSplitRulesToDisk();
        }
    }

    //реальная диагностика сети, прав, dns anti-poison и api
    [RelayCommand]
    private async Task RunDiagnosticsAsync()
    {
        _hasRunDiagnostics = true;
        IsDiagBusy = true;
        DiagSummary = LocalizationService.Get("UiAv_DiagRunning", "Checking privileges, DNS Anti-Poison, and API availability...");
        try
        {
            var (hasPriv, privNote) = CheckTunnelPrivileges();
            var conflict = _platformAdapter?.DetectConflictingVpn();

            string[] resolved = [];
            try
            {
                var ips = await ApiService.ResolveAllHostsAntiPoisonAsync("api.obxodka.one").ConfigureAwait(false);
                resolved = [.. ips.Select(static ip => ip.ToString())];
            }
            catch
            {
                // ignored
            }

            var sw = Stopwatch.StartNew();
            var (apiOk, _, _) = await _apiService.GetServersAsync().ConfigureAwait(false);
            sw.Stop();

            var report = new StringBuilder();
            _ = report.AppendLine(LocalizationService.Format("UiAv_DiagOsLine", "OS: {0}", RuntimeInformation.OSDescription));
            var privStatus = hasPriv ? "✔ OK" : LocalizationService.Get("UiAv_DiagPrivFail", "✖ No privileges");
            _ = report.AppendLine(LocalizationService.Format("UiAv_DiagTunLine", "Tunnel privileges: {0} ({1})", privStatus, privNote));
            var apiStatus = apiOk
                ? LocalizationService.Format("UiAv_DiagApiOk", "✔ Reachable ({0} ms)", sw.ElapsedMilliseconds)
                : LocalizationService.Get("UiAv_DiagApiFail", "✖ Unreachable");
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"API Obxodka: {apiStatus}");
            var dnsStr = resolved.Length > 0
                ? string.Join(", ", resolved)
                : LocalizationService.Get("UiAv_DiagDnsUnresolved", "failed to resolve");
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"DNS Anti-Poison: {dnsStr}");
            _ = report.AppendLine(LocalizationService.Format("UiAv_DiagMtuLine", "Smart MTU: {0} bytes", SmartMtuEngine.CurrentMtu));
            _ = report.Append(LocalizationService.Format(
                "UiAv_DiagConflictLine",
                "VPN conflicts: {0}",
                conflict ?? LocalizationService.Get("UiAv_DiagConflictNone", "none detected")));

            _ = await Dispatcher.UIThread.InvokeAsync(() => DiagSummary = report.ToString());
        }
        finally
        {
            _ = await Dispatcher.UIThread.InvokeAsync(() => IsDiagBusy = false);
        }
    }

    //выход из аккаунта с гарантированной остановкой туннеля
    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (_orchestrator is not null && _orchestrator.IsRunning)
        {
            await _orchestrator.StopVpnAsync().ConfigureAwait(false);
        }

        await AuthManager.ClearSessionAsync().ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            IsLoggedIn = false;
            UserEmail = "—";
            UpdateBalanceDisplay(0);
            Servers.Clear();
            _rawDevices = [];
            Devices.Clear();
            SelectedServer = null;
            ActiveTab = "vpn";
        });
    }

    //синхронная остановка туннеля при закрытии окна
    public void ShutdownBlocking()
    {
        try
        {
            if (_orchestrator is not null && _orchestrator.IsRunning)
            {
#pragma warning disable RS0030 //синхронное закрытие окна ждет остановку туннеля и откат маршрутов ос
                _ = _orchestrator.StopVpnAsync().Wait(TimeSpan.FromSeconds(4));
#pragma warning restore RS0030
            }
        }
        catch
        {
            // ignored
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        LocalizationService.LanguageChanged -= OnLanguageChanged;
        if (_orchestrator is not null)
        {
            _orchestrator.OnStateChanged -= HandleOrchestratorStateChanged;
            _orchestrator.OnTrafficUpdated -= OnVpnTrafficUpdated;
            _orchestrator.OnLogUpdated -= OnVpnLogUpdated;
            _orchestrator.OnErrorOccurred -= OnVpnErrorOccurred;
            _orchestrator.OnForceLogoutRequested -= OnVpnForceLogout;
            _orchestrator.Dispose();
        }

        _daemonPollCts?.Cancel();
        _daemonPollCts?.Dispose();
        _daemonPollCts = null;
        _platformAdapterDisposable?.Dispose();
        _httpClient.Dispose();
        _httpHandler.Dispose();
    }

    private async Task RefreshAccountDataAsync()
    {
        var profileTask = _apiService.GetProfileAsync();
        var refTask = _apiService.GetMyReferralCodeAsync();
        var serversTask = RefreshServersAsync();

        await Task.WhenAll(profileTask, refTask, serversTask).ConfigureAwait(false);

        var (pOk, profile, _) = await profileTask.ConfigureAwait(false);
        var (rOk, refData, _) = await refTask.ConfigureAwait(false);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (pOk && profile is not null)
            {
                UpdateBalanceDisplay(profile.BalanceSeconds);
            }

            if (rOk && refData is not null && !string.IsNullOrWhiteSpace(refData.Code))
            {
                ReferralCode = refData.Code;
            }
        });
    }

    private void HandleOrchestratorStateChanged(AppVpnState state) =>
        Dispatcher.UIThread.Post(() =>
        {
            VpnState = state;
            IsConnected = state == AppVpnState.Connected;
            IsConnecting = state is AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Disconnecting;

            (VpnStatusText, ConnectButtonText, StatusAccentBrush, ConnectRingBrush, ConnectOuterRingBrush, ConnectMiddleRingBrush) = state switch
            {
                AppVpnState.Connected => (
                    VpnStatusMessages.Protected,
                    VpnStatusMessages.StopAction,
                    new SolidColorBrush(Color.Parse("#10B981")),
                    new SolidColorBrush(Color.Parse("#60CDFF")),
                    new SolidColorBrush(Color.Parse("#5010B981")),
                    new SolidColorBrush(Color.Parse("#3660CDFF"))),
                AppVpnState.Connecting or AppVpnState.Reconnecting => (
                    VpnStatusMessages.Connecting,
                    LocalizationService.Get("UiDlg_CancelUpper", "CANCEL"),
                    new SolidColorBrush(Color.Parse("#F59E0B")),
                    new SolidColorBrush(Color.Parse("#F59E0B")),
                    new SolidColorBrush(Color.Parse("#48F59E0B")),
                    new SolidColorBrush(Color.Parse("#2CF59E0B"))),
                AppVpnState.Disconnecting => (
                    VpnStatusMessages.Disconnecting,
                    VpnStatusMessages.StopAction,
                    new SolidColorBrush(Color.Parse("#F59E0B")),
                    new SolidColorBrush(Color.Parse("#F59E0B")),
                    new SolidColorBrush(Color.Parse("#48F59E0B")),
                    new SolidColorBrush(Color.Parse("#2CF59E0B"))),
                AppVpnState.Error => (
                    VpnStatusMessages.DefaultConnectionError,
                    VpnStatusMessages.StartAction,
                    new SolidColorBrush(Color.Parse("#EF4444")),
                    new SolidColorBrush(Color.Parse("#EF4444")),
                    new SolidColorBrush(Color.Parse("#48EF4444")),
                    new SolidColorBrush(Color.Parse("#2CEF4444"))),
                _ => (
                    VpnStatusMessages.Disconnected,
                    VpnStatusMessages.StartAction,
                    new SolidColorBrush(Color.Parse("#60CDFF")),
                    new SolidColorBrush(Color.Parse("#0078D4")),
                    new SolidColorBrush(Color.Parse("#4060CDFF")),
                    new SolidColorBrush(Color.Parse("#2660CDFF")))
            };

            if (state == AppVpnState.Connected)
            {
                _connectedAtUtc ??= DateTimeOffset.UtcNow;
                var ip = OctopusEngine.Current.AssignedIp;
                AssignedIpText = string.IsNullOrWhiteSpace(ip) ? "100.64.0.x" : ip;
                ActiveProtocolText = OctopusEngine.Current.ActiveProtocol ?? "AUTO";
                ActiveMtuText = $"{SmartMtuEngine.CurrentMtu} B";
            }
            else if (state is AppVpnState.Disconnected or AppVpnState.Error)
            {
                _connectedAtUtc = null;
                AssignedIpText = VpnStatusMessages.IpNotAssigned;
                DownloadSpeedText = "0 B/s";
                UploadSpeedText = "0 B/s";
                UptimeText = "00:00:00";
            }
        });

    private void OnVpnTrafficUpdated(AppTrafficStats stats) =>
        Dispatcher.UIThread.Post(() =>
        {
            DownloadSpeedText = FormatSpeed(stats.DownloadSpeedBps);
            UploadSpeedText = FormatSpeed(stats.UploadSpeedBps);
            var rxTotal = OctopusEngine.Current.TotalBytesReceived;
            var txTotal = OctopusEngine.Current.TotalBytesSent;
            TotalTrafficText = $"↓ {FormatBytes(rxTotal)}  ·  ↑ {FormatBytes(txTotal)}";
            TotalTrafficShortText = FormatBytes(rxTotal + txTotal);
            ActiveMtuText = $"{SmartMtuEngine.CurrentMtu} B";
            ActiveProtocolText = OctopusEngine.Current.ActiveProtocol ?? "AUTO";
            if (_connectedAtUtc.HasValue)
            {
                var elapsed = DateTimeOffset.UtcNow - _connectedAtUtc.Value;
                UptimeText = $"{elapsed:hh\\:mm\\:ss}";
            }

            TrafficSampleReceived?.Invoke(stats.DownloadSpeedBps, stats.UploadSpeedBps);
        });

    private void OnVpnLogUpdated(string msg) =>
        Dispatcher.UIThread.Post(() =>
        {
            SessionLogs.Add($"[{DateTime.Now:HH:mm:ss}] {msg}");
            while (SessionLogs.Count > 50)
            {
                SessionLogs.RemoveAt(0);
            }
        });

    private void OnVpnErrorOccurred(string error) =>
        ShowBanner(
            error,
            isError: true,
            showPrivilegeAction: OperatingSystem.IsLinux() &&
                                 error.Contains("Operation not permitted", StringComparison.OrdinalIgnoreCase));

    private void OnVpnForceLogout(string reason)
    {
        ShowBanner(LocalizationService.Format("UiAv_SessionEndedFmt", "Session ended: {0}", reason), isError: true);
        _ = LogoutAsync();
    }

    private void ShowBanner(string message, bool isError, bool showPrivilegeAction = false) =>
        Dispatcher.UIThread.Post(() =>
        {
            BannerMessage = message;
            IsBannerError = isError;
            IsPrivilegeActionVisible = showPrivilegeAction;
            IsBannerVisible = true;
        });

    private void UpdateBalanceDisplay(long balanceSeconds)
    {
        _lastBalanceSeconds = balanceSeconds;
        var span = TimeSpan.FromSeconds(Math.Max(0, balanceSeconds));
        BalanceHoursText = LocalizationService.Format("UiAv_BalanceHoursFmt", "{0:F1} h", span.TotalHours);
        BalanceDaysText = LocalizationService.Format("UiAv_BalanceDaysFmt", "{0} d {1} h", (int)span.TotalDays, span.Hours);
    }

    private void OnLanguageChanged() =>
        Dispatcher.UIThread.Post(RefreshDynamicLocalization);

    private void RefreshDynamicLocalization()
    {
        _isLoadingSettings = true;
        try
        {
            SelectedLanguageOption = FindLanguageOption(LocalizationService.CurrentLanguageCode);
            RebuildProtocolOptions();
        }
        finally
        {
            _isLoadingSettings = false;
        }

        HandleOrchestratorStateChanged(VpnState);
        UpdateBalanceDisplay(_lastBalanceSeconds);
        RebuildDevicesList();

        foreach (var server in Servers)
        {
            server.RefreshLocalization();
        }

        if (SelectedServer is null)
        {
            var disconnectedText = LocalizationService.Get("UiDlg_NoConnection", "Not connected");
            NodeHostText = disconnectedText;
            NodeEndpointShortText = disconnectedText;
            SelectedServerLocationText = LocalizationService.Get("UiAv_SelectServerEllipsis", "Select server...");
        }
        else
        {
            SelectedServerLocationText = SelectedServer.Location;
            NodeHostText = $"{SelectedServer.Location} ({SelectedServer.Endpoint})";
        }

        if (!_hasRunDiagnostics)
        {
            DiagSummary = LocalizationService.Get("UiAv_DiagInitialHint", "Click \"Run diagnostics\" to check privileges, DNS, and API.");
        }
    }

    private static LanguageOption FindLanguageOption(string? code) =>
        LocalizationService.SupportedLanguages.FirstOrDefault(
            o => string.Equals(o.Code, code, StringComparison.OrdinalIgnoreCase))
        ?? LocalizationService.SupportedLanguages[0];

    private void RebuildDevicesList()
    {
        var myHwid = PlatformServices.DeviceInfo.DeviceId;
        var activeNow = LocalizationService.Get("Acct_ActiveNow", "Active now");
        Devices.Clear();
        foreach (var d in _rawDevices)
        {
            var isCurrent = string.Equals(d.Hwid, myHwid, StringComparison.OrdinalIgnoreCase);
            d.IsCurrentDevice = isCurrent;
            var lastActiveText = isCurrent
                ? activeNow
                : LocalizationService.Format("UiDev_ActiveAt", "Active: {0}", d.LastActive.ToLocalTime().ToString("dd.MM.yyyy HH:mm"));
            Devices.Add(new DeviceListItem(d, d.Name ?? d.Hwid ?? "Device", lastActiveText, isCurrent));
        }
    }

    private void LoadSettingsFromPreferences()
    {
        _isLoadingSettings = true;
        try
        {
            KillSwitchEnabled = PlatformServices.Preferences.Get(AppPreferenceKeys.KillSwitch, true);
            AutoReconnectEnabled = PlatformServices.Preferences.Get(AppPreferenceKeys.AutoReconnect, true);
            AdBlockDnsEnabled = PlatformServices.Preferences.Get(AppPreferenceKeys.UseAdblockDns, false);
            var blockIpv6 = PlatformServices.Preferences.Get(AppPreferenceKeys.BlockIpv6, false);
            BlockIpv6Enabled = blockIpv6;
            PlatformServices.Preferences.Set(AppPreferenceKeys.BypassRuSites, true);
            var preferredProtocol = ProtocolPipelineRegistry.GetPreferredProtocol();
            SelectedProtocolOption = FindProtocolOption(preferredProtocol);
            ForceWebSocketEnabled = string.Equals(preferredProtocol, "OBXODKA-WS", StringComparison.OrdinalIgnoreCase);
            TelemetryEnabled = PlatformServices.Preferences.Get(AppPreferenceKeys.UseTelemetry, true);
        }
        finally
        {
            _isLoadingSettings = false;
        }
    }

    private ProtocolOptionItem FindProtocolOption(string protocolId) =>
        ProtocolOptions.FirstOrDefault(o => string.Equals(o.Id, protocolId, StringComparison.OrdinalIgnoreCase))
        ?? ProtocolOptions[0];

    private void RebuildProtocolOptions()
    {
        var selectedId = SelectedProtocolOption?.Id ?? ProtocolPipelineRegistry.GetPreferredProtocol();
        ProtocolOptions.Clear();
        ProtocolOptions.Add(new(
            ProtocolPipelineRegistry.AutoProtocolId,
            LocalizationService.Get("UiAv_AutoRecommended", "Auto (Recommended)"),
            LocalizationService.Get("UiAv_AutoRecommendedDesc", "Smart selection and instant transport rotation during blocks")));

        foreach (var factory in ProtocolPipelineRegistry.GetRegisteredFactories())
        {
            var title = factory.Kind == TransportProtocolKind.ObxodkaReality
                ? $"{factory.FriendlyName} (OBX-V8)"
                : $"{factory.FriendlyName} ({factory.TransportSummary})";
            ProtocolOptions.Add(new ProtocolOptionItem(factory.DisplayName, title, factory.Description));
        }

        SelectedProtocolOption = FindProtocolOption(selectedId);
        OnPropertyChanged(nameof(SelectedProtocolDescription));
    }

    private void LoadSplitRulesFromDisk()
    {
        try
        {
            if (File.Exists(AvaloniaStoragePaths.SplitRulesPath))
            {
                var json = File.ReadAllText(AvaloniaStoragePaths.SplitRulesPath);
                var list = JsonSerializer.Deserialize(json, AvaloniaJsonContext.Default.ListString);
                if (list is not null)
                {
                    foreach (var r in list)
                    {
                        SplitRules.Add(r);
                    }
                }
            }
        }
        catch
        {
            // ignored
        }
    }

    private void SaveSplitRulesToDisk()
    {
        List<string> snapshot = [.. SplitRules];
        var json = JsonSerializer.Serialize(snapshot, AvaloniaJsonContext.Default.ListString);
        File.WriteAllText(AvaloniaStoragePaths.SplitRulesPath, json, new UTF8Encoding(false));
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows10.0.19041.0")]
    private void SyncWindowsSplitPolicy()
    {
        var rules = SplitRules.ToList();
        var policy = WindowsSplitTunnelEngine.Policy;
        policy.Enabled = true;
        policy.BypassRuGov = true;
        policy.BypassRuBanks = true;
        policy.BypassRuMedia = true;
        policy.BypassRuMarketplaces = true;
        policy.BypassAllRuTlds = true;
        policy.SetBypassedExecutables(rules.Where(static r => r.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)));
        policy.SetCustomRules(rules.Where(static r => !r.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)));
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private async Task ToggleVpnViaDaemonAsync()
    {
        if (_daemonClient is null)
        {
            return;
        }

        if (VpnState is AppVpnState.Connected or AppVpnState.Connecting or AppVpnState.Reconnecting)
        {
            var stopResp = await _daemonClient.StopVpnAsync().ConfigureAwait(false);
            if (!stopResp.Ok && !string.IsNullOrWhiteSpace(stopResp.Error))
            {
                ShowBanner(stopResp.Error, isError: true);
                return;
            }

            if (stopResp.Status is not null)
            {
                ApplyDaemonStatus(stopResp.Status);
            }

            StopDaemonPolling();
            return;
        }

        if (SelectedServer is null)
        {
            await RefreshServersAsync().ConfigureAwait(false);
            if (SelectedServer is null)
            {
                ShowBanner(LocalizationService.Get("UiAv_NoServers", "No servers available. Check your internet connection."), isError: true);
                return;
            }
        }

        var session = await AuthManager.LoadSessionAsync().ConfigureAwait(false);
        var target = SelectedServer.Dto;
        var fallbacks = _rawServers.Where(s => s.Ip != target.Ip).ToList();
        HandleOrchestratorStateChanged(AppVpnState.Connecting);
        var resp = await _daemonClient.StartVpnAsync(
            target.Ip,
            target.Port,
            fallbacks,
            SelectedProtocolOption?.Id,
            KillSwitchEnabled,
            AutoReconnectEnabled,
            AdBlockDnsEnabled,
            BlockIpv6Enabled,
            session.JwtToken,
            session.Password,
            session.VpnConfig).ConfigureAwait(false);

        if (!resp.Ok && !string.IsNullOrWhiteSpace(resp.Error))
        {
            HandleOrchestratorStateChanged(AppVpnState.Error);
            ShowBanner(resp.Error, isError: true);
            return;
        }

        if (resp.Status is not null)
        {
            ApplyDaemonStatus(resp.Status);
        }

        StartDaemonPolling();
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private void StartDaemonPolling()
    {
        StopDaemonPolling();
        if (_daemonClient is null)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        _daemonPollCts = cts;
        var token = cts.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested && !_disposed)
                {
                    await Task.Delay(1000, token).ConfigureAwait(false);
                    var statusResp = await _daemonClient.GetStatusAsync(token).ConfigureAwait(false);
                    if (statusResp is { Ok: true, Status: not null })
                    {
                        ApplyDaemonStatus(statusResp.Status);
                        if (string.Equals(statusResp.Status.State, nameof(AppVpnState.Disconnected), StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(statusResp.Status.State, nameof(AppVpnState.Error), StringComparison.OrdinalIgnoreCase))
                        {
                            break;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // штатная остановка опроса
            }
        }, token);
    }

    private void StopDaemonPolling()
    {
        var cts = Interlocked.Exchange(ref _daemonPollCts, null);
        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void ApplyDaemonStatus(DaemonStatusDto dto)
    {
        var state = Enum.TryParse<AppVpnState>(dto.State, ignoreCase: true, out var parsed)
            ? parsed
            : AppVpnState.Disconnected;
        HandleOrchestratorStateChanged(state);
        Dispatcher.UIThread.Post(() =>
        {
            if (!string.IsNullOrWhiteSpace(dto.LastError) && state is AppVpnState.Error or AppVpnState.Disconnected)
            {
                ShowBanner(dto.LastError, isError: true);
            }

            if (!string.IsNullOrWhiteSpace(dto.AssignedIp))
            {
                AssignedIpText = dto.AssignedIp;
            }

            if (!string.IsNullOrWhiteSpace(dto.ActiveProtocol))
            {
                ActiveProtocolText = dto.ActiveProtocol;
            }

            if (dto.Mtu > 0)
            {
                ActiveMtuText = $"{dto.Mtu} B";
            }

            DownloadSpeedText = FormatSpeed(dto.DownloadBps);
            UploadSpeedText = FormatSpeed(dto.UploadBps);
            TotalTrafficText = $"↓ {FormatBytes(dto.TotalDownloadBytes)}  ·  ↑ {FormatBytes(dto.TotalUploadBytes)}";
            TotalTrafficShortText = FormatBytes(dto.TotalDownloadBytes + dto.TotalUploadBytes);
            TrafficSampleReceived?.Invoke(dto.DownloadBps, dto.UploadBps);
        });
    }

    private static (bool HasPrivileges, string Note) CheckTunnelPrivileges()
    {
        if (OperatingSystem.IsLinux())
        {
            var hasCap = LinuxTunNative.HasNetAdminPrivilege();
            var hasTun = File.Exists(LinuxTunNative.TunDevicePath);
            return hasCap && hasTun
                ? (true, "root + /dev/net/tun")
                : (false, LocalizationService.Get("UiAv_PrivLinuxRoot", "Root privileges are required to configure Linux routes (run via sudo or pkexec)."));
        }

        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent();
            var isAdmin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            return isAdmin
                ? (true, LocalizationService.Get("UiAv_PrivWinAdmin", "Administrator (Wintun)"))
                : (false, LocalizationService.Get("UiAv_PrivWinNeedAdmin", "To start Wintun on Windows, run the app as administrator."));
        }

        return (false, LocalizationService.Get("UiAv_PrivOsUnsupported", "OS is not supported."));
    }

    private static async Task<int?> MeasureTcpPingMsAsync(string ip, int port)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(1500));
        using var client = new TcpClient();
        var sw = Stopwatch.StartNew();
        try
        {
            await client.ConnectAsync(ip, port, cts.Token).ConfigureAwait(false);
            sw.Stop();
            return (int)sw.ElapsedMilliseconds;
        }
        catch
        {
            return null;
        }
    }

    private static string FormatSpeed(long bps) => bps switch
    {
        >= 1024 * 1024 => $"{bps / (1024.0 * 1024.0):F2} MB/s",
        >= 1024 => $"{bps / 1024.0:F1} KB/s",
        _ => $"{bps} B/s"
    };

    private static string FormatBytes(long bytes) => bytes switch
    {
        >= 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB",
        >= 1024L * 1024 => $"{bytes / (1024.0 * 1024.0):F1} MB",
        >= 1024L => $"{bytes / 1024.0:F1} KB",
        _ => $"{bytes} B"
    };
}

//пункт выпадающего списка выбора протокола подключения
public sealed record ProtocolOptionItem(string Id, string Title, string Description);

//элемент списка устройств с локализованным временем последней активности
public sealed record DeviceListItem(DeviceItem Model, string Name, string LastActiveText, bool IsCurrentDevice);
