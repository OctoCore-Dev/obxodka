namespace obxodka.Pages.Vpn;

//стейт-машин подключения vpn, обработка ошибок, ip адреса и индикаторов
public sealed partial class VpnView
{
    //обработка смены активного протокола туннеля
    private void HandleProtocolChanged() => UpdateActiveNode();

    //переключение состояния vpn по нажатию системной плитки быстрого доступа
    public void TriggerTileToggle() =>
        MainThread.BeginInvokeOnMainThread(() => OnConnectClickedAsync(null, EventArgs.Empty));

    //обработка событий системного лога vpn
    private void HandleVpnLog(string logMsg) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_vpnService.CurrentState is AppVpnState.Disconnected or AppVpnState.Disconnecting or AppVpnState.Error)
            {
                return;
            }

            StatusLabel.Text = logMsg;
        });

    //переподключение по нажатию в системном уведомлении
    private void HandleNotificationReconnect()
    {
        MainThread.BeginInvokeOnMainThread(async void () =>
        {
            try
            {
                if (ParentPage is not null)
                {
                    await ParentPage.SwitchTabAsync("vpn");
                }

                if (_vpnService.CurrentState is AppVpnState.Disconnected or AppVpnState.Error)
                {
                    OnConnectClickedAsync(null, EventArgs.Empty);
                }
            }
            catch
            {
                // ignored
            }
        });
    }

    //обновление отображения активного протокола туннеля в верхней плашке статуса
    public void UpdateActiveNode() =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (NodeHostLabel is null)
            {
                return;
            }

            var state = _vpnService.CurrentState;
            var offlineText = LocalizationService.Get("UiDlg_NoConnection", "Not connected");
            NodeHostLabel.Text = state switch
            {
                AppVpnState.Disconnected or AppVpnState.Error => offlineText,
                AppVpnState.Disconnecting => VpnStatusMessages.Disconnecting,
                AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Connected =>
                    ProtocolPipelineRegistry.FormatLiveStatusBadge(OctopusEngine.Current.ActiveProtocol),
                _ => offlineText
            };
        });


    //обновление статуса и цвета ip адреса
    private void UpdateIpStatusDisplay(string text, Color textColor, Color iconColor)
    {
        if (OctopusEngine.Current is { IsConnected: true })
        {
            var v4 = OctopusEngine.Current.AssignedIp;
            var v6 = OctopusEngine.Current.AssignedIpV6;
            var ip = _showIpV6 && !string.IsNullOrWhiteSpace(v6) ? v6 : v4;
            var tag = _showIpV6 && !string.IsNullOrWhiteSpace(v6) ? "v6" : "v4";
            IpAddressLabel.Text = !string.IsNullOrWhiteSpace(ip) ? ip : text;
            IpAddressLabel.TextColor = textColor;
            IpStatusIcon.IconColor = iconColor;
            IpVersionBadge.IsVisible = true;
            IpVersionLabel.Text = tag;
            IpCopyButton.IsVisible = true;
        }
        else
        {
            _showIpV6 = false;
            IpAddressLabel.Text = text;
            IpAddressLabel.TextColor = textColor;
            IpStatusIcon.IconColor = iconColor;
            IpVersionBadge.IsVisible = false;
            IpVersionLabel.Text = "v4";
            IpCopyButton.IsVisible = false;
        }
    }

    //переключение между отображением ipv4 и ipv6
    private void OnToggleIpVersionClicked(object? sender, EventArgs e)
    {
        if (OctopusEngine.Current is not { IsConnected: true })
        {
            return;
        }

        ThemeAudioService.PlayClick();
        _showIpV6 = !_showIpV6;
        var v4 = OctopusEngine.Current.AssignedIp;
        var v6 = OctopusEngine.Current.AssignedIpV6;
        var currentIp = _showIpV6 && !string.IsNullOrWhiteSpace(v6) ? v6 : v4;
        var tag = _showIpV6 && !string.IsNullOrWhiteSpace(v6) ? "v6" : "v4";

        IpAddressLabel.Text = currentIp;
        IpAddressLabel.TextColor = GetAppColor("TextPrimary", Colors.White);
        IpVersionBadge.IsVisible = true;
        IpVersionLabel.Text = tag;
        IpCopyButton.IsVisible = true;
    }

    //копирование ip адреса в буфер обмена
    private async void OnCopyIpClickedAsync(object? sender, EventArgs e)
    {
        try
        {
            if (OctopusEngine.Current is not { IsConnected: true })
            {
                return;
            }

            var v4 = OctopusEngine.Current.AssignedIp;
            var v6 = OctopusEngine.Current.AssignedIpV6;
            var currentIp = _showIpV6 && !string.IsNullOrWhiteSpace(v6) ? v6 : v4;
            var tag = _showIpV6 && !string.IsNullOrWhiteSpace(v6) ? "v6" : "v4";

            if (string.IsNullOrWhiteSpace(currentIp) || currentIp == "0.0.0.0")
            {
                return;
            }

            ThemeAudioService.PlayClick();
            await Clipboard.Default.SetTextAsync(currentIp);
            var prevColor = IpAddressLabel.TextColor;
            var successColor = GetAppColor("Success", s_greenText);
            IpAddressLabel.Text = LocalizationService.Format("UiVpn_CopiedBadge", "{0} copied!", tag.ToUpperInvariant());
            IpAddressLabel.TextColor = successColor;
            IpCopyIcon.Icon = FluentIcons.Checkmark20;
            IpCopyIcon.IconColor = successColor;
            await Task.Delay(1100);
            if (!OctopusEngine.Current.IsConnected)
            {
                return;
            }

            var refreshedV4 = OctopusEngine.Current.AssignedIp;
            var refreshedV6 = OctopusEngine.Current.AssignedIpV6;
            var refreshedIp = _showIpV6 && !string.IsNullOrWhiteSpace(refreshedV6) ? refreshedV6 : refreshedV4;
            IpAddressLabel.Text = refreshedIp;
            IpAddressLabel.TextColor = prevColor;
            IpCopyIcon.Icon = FluentIcons.Copy20;
            IpCopyIcon.IconColor = GetAppColor("TextSecondary", s_grayText);
        }
        catch
        {
            //игнор
        }
    }

    //обработка сетевых ошибок подключения vpn
    private void HandleVpnError(string err)
    {
        if (string.IsNullOrWhiteSpace(err) ||
            err.Contains("canceled", StringComparison.OrdinalIgnoreCase) ||
            err.Contains("cancelled", StringComparison.OrdinalIgnoreCase) ||
            err.Contains("OperationCanceledException", StringComparison.OrdinalIgnoreCase) ||
            err.Contains("StatusCode=\"Cancelled\"", StringComparison.OrdinalIgnoreCase) ||
            err.Contains("Call canceled by the client", StringComparison.OrdinalIgnoreCase))
        {
            AppLogger.Log($"[VPN DISCONNECT] Нормальное завершение соединения: {err}");
            return;
        }

        PlatformServices.Notification.ShowUnexpectedDisconnectNotification();

        var friendlyMessage = FormatUserFriendlyError(err);
        _lastErrorMessage = friendlyMessage;

        MainThread.BeginInvokeOnMainThread(async void () =>
        {
            try
            {
                StatusLabel.Text = friendlyMessage;
                StatusLabel.TextColor = GetAppColor("Error", s_redDot);
                try
                {
                    await NeoAlert.ShowAsync(
                        LocalizationService.Get("UiVpn_NetFailureTitle", "Network failure"),
                        friendlyMessage);
                }
                catch
                {
                    // ignored
                }
            }
            catch
            {
                // ignored
            }
        });
    }

    //преобразование технических ошибок в понятный текст
    private static string FormatUserFriendlyError(string rawError)
    {
        if (string.IsNullOrWhiteSpace(rawError))
        {
            return LocalizationService.Get("UiVpn_CannotConnect", "Could not establish a connection to the server.");
        }

        if (rawError.Contains("Таймаут", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("Timeout", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("timed out", StringComparison.OrdinalIgnoreCase))
        {
            return LocalizationService.Get(
                "UiVpn_ConnTimeout",
                "Could not connect to server (response timeout).\n\nPossible causes:\n• ISP blocking TLS/protocol\n• Unstable internet connection\n\nPlease try again.");
        }

        if (rawError.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("Unauthenticated", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("Device revoked", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("Missing certificate", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("401") ||
            rawError.Contains("Old certificate", StringComparison.OrdinalIgnoreCase))
        {
            return LocalizationService.Get(
                "UiVpn_KeyExpired",
                "Key expired or device is not authorized. Please sign in to your account again.");
        }

        if (rawError.Contains("PINNING MISMATCH", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("RemoteCertificateNameMismatch", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("RemoteCertificateChainErrors", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("The remote certificate is invalid", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("RemoteCertificateValidationCallback", StringComparison.OrdinalIgnoreCase))
        {
            return LocalizationService.Get(
                "UiVpn_CertVerifyFailed",
                "Server security certificate verification failed. Please refresh the server list or contact support.");
        }

        if (rawError.Contains("50052") || rawError.Contains("50051") ||
            rawError.Contains("Unavailable", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("SocketException", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("не получен нужный отклик", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("от другого компьютера за требуемое время", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("GOAWAY", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("The SSL connection could not be established", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("reset by peer", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("forcibly closed", StringComparison.OrdinalIgnoreCase))
        {
            return LocalizationService.Get(
                "UiVpn_TempUnavailable",
                "Server temporarily unavailable or the connection dropped.\n\nPlease check your internet connection or try again.");
        }

        if (rawError.Contains("No such host is known", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("NameResolutionFailure", StringComparison.OrdinalIgnoreCase))
        {
            return LocalizationService.Get(
                "UiVpn_ServerNotFound",
                "Could not find server. Check your device's internet connection.");
        }

        var firstLine = rawError.Split(s_errorSeparators, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
        return firstLine.Length > 120 ? firstLine[..120] + "..." : firstLine;
    }

    //сброс индикаторов сетевого пинг
    private void ResetPingIndicators()
    {
        var muted = GetAppColor("TextMuted", s_grayText);
        var border = GetAppColor("BorderMedium", s_grayStroke);
        PingValueLabel.Text = "-- ms";
        PingDot.Color = muted;
        PingBadge.Stroke = border;
        PingValueLabel.TextColor = muted;
    }

    //обработка изменения задержки сети от ядра туннеля
    private void HandlePingUpdated(long rtt)
    {
        PlatformThrottler.Post("ui:ping", TimeSpan.FromMilliseconds(250), () =>
        {
            if (OctopusEngine.Current is { IsConnected: true })
            {
                UpdateIpStatusDisplay(
                    OctopusEngine.Current.AssignedIp,
                    GetAppColor("TextPrimary", Colors.White),
                    GetAppColor("Accent", s_cyanAccent));
                PingValueLabel.Text = $"{rtt} ms";
                switch (rtt)
                {
                    case < 75:
                        {
                            var sc = GetAppColor("Success", s_greenDot);
                            PingDot.Color = sc;
                            PingBadge.Stroke = sc;
                            PingValueLabel.TextColor = sc;
                            break;
                        }
                    case < 150:
                        {
                            var wc = GetAppColor("Warning", s_amberDot);
                            PingDot.Color = wc;
                            PingBadge.Stroke = wc;
                            PingValueLabel.TextColor = wc;
                            break;
                        }
                    default:
                        {
                            var ec = GetAppColor("Error", s_redDot);
                            PingDot.Color = ec;
                            PingBadge.Stroke = ec;
                            PingValueLabel.TextColor = ec;
                            break;
                        }
                }
            }
            else
            {
                ResetPingIndicators();
            }
        });
    }

    //обработка смены состояния vpn туннеля с защитой от устаревших переходов
    private void HandleAppVpnStateChanged(AppVpnState state)
    {
        var generation = Interlocked.Increment(ref _vpnUiStateGeneration);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_disposed || generation != Volatile.Read(ref _vpnUiStateGeneration))
            {
                return;
            }

            try
            {
                ServerSelectorButton.Opacity =
                    state is AppVpnState.Connected or AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Disconnecting
                        ? 0.55
                        : 1.0;
                var muted = GetAppColor("TextMuted", s_grayText);
                var textPrimary = GetAppColor("TextPrimary", Colors.White);
                var accent = GetAppColor("Accent", s_cyanAccent);

                switch (state)
                {
                    case AppVpnState.Disconnected:
                        if (_isHotSwapping)
                        {
                            break;
                        }

                        _isBusy = false;
                        _isErrorState = false;
                        _errorTransitionFactor = 0f;
                        StopLoaderAnimation();
                        StopGraphAnimation();
                        ResetPingIndicators();
                        TriggerShockwave(false);
                        UpdateIpStatusDisplay(VpnStatusMessages.IpNotAssigned, muted, muted);
                        UpdateActiveNode();
                        ConnectButtonCore.IsEnabled = true;
                        SetNeonState(
                            GetStatusTextForState(AppVpnState.Disconnected, VpnStatusMessages.Disconnected),
                            GetButtonTextForState(AppVpnState.Disconnected, VpnStatusMessages.StartAction),
                            AppVpnState.Disconnected);
                        ParentPage?.NotifyVpnDisconnected();
                        break;

                    case AppVpnState.Connected:
                        _isBusy = false;
                        _isErrorState = false;
                        _errorTransitionFactor = 0f;
                        StartLoaderAnimation(false);
                        StartGraphAnimation();
                        AnimateReactorMorph(1.0f, 650);
                        TriggerShockwave(true);
                        UpdateIpStatusDisplay(OctopusEngine.Current.AssignedIp, textPrimary, accent);
                        UpdateActiveNode();
                        ConnectButtonCore.IsEnabled = true;
                        SetNeonState(
                            GetStatusTextForState(AppVpnState.Connected, VpnStatusMessages.Protected),
                            GetButtonTextForState(AppVpnState.Connected, VpnStatusMessages.StopAction),
                            AppVpnState.Connected);
                        ParentPage?.NotifyVpnConnected();
                        break;

                    case AppVpnState.Error:
                        _isBusy = false;
                        _isErrorState = true;
                        StopGraphAnimation();
                        ResetPingIndicators();
                        AnimateErrorMorph(1.0f, 350);
                        TriggerShockwave(false);
                        UpdateIpStatusDisplay(VpnStatusMessages.IpNotAssigned, muted, muted);
                        UpdateActiveNode();
                        ConnectButtonCore.IsEnabled = true;
                        PlatformServices.Notification.ShowUnexpectedDisconnectNotification();
                        var errDisplay = !string.IsNullOrWhiteSpace(_lastErrorMessage)
                            ? _lastErrorMessage
                            : GetStatusTextForState(AppVpnState.Error, VpnStatusMessages.DefaultConnectionError);
                        SetNeonState(
                            errDisplay,
                            GetButtonTextForState(AppVpnState.Error, VpnStatusMessages.Retry),
                            AppVpnState.Error);
                        ParentPage?.NotifyVpnDisconnected();
                        StopLoaderAnimation();
                        break;

                    case AppVpnState.Connecting:
                    case AppVpnState.Reconnecting:
                        _isErrorState = false;
                        _errorTransitionFactor = 0f;
                        _reactorTransitionFactor = 0f;
                        ResetPingIndicators();
                        StartLoaderAnimation();
                        ConnectButtonCore.IsEnabled = true;
                        UpdateIpStatusDisplay(VpnStatusMessages.IpAcquiring, accent, accent);
                        UpdateActiveNode();
                        SetNeonState(
                            GetStatusTextForState(state, VpnStatusMessages.Connecting),
                            GetButtonTextForState(state, VpnStatusMessages.PleaseWait),
                            state);
                        break;

                    case AppVpnState.Disconnecting:
                        StopGraphAnimation();
                        ResetPingIndicators();
                        ConnectButtonCore.IsEnabled = false;
                        UpdateIpStatusDisplay(VpnStatusMessages.Disconnecting, muted, muted);
                        NodeHostLabel.Text = VpnStatusMessages.Disconnecting;
                        StatusLabel.Text = VpnStatusMessages.Disconnecting;
                        ConnectButtonText.Text = GetButtonTextForState(AppVpnState.Disconnecting, VpnStatusMessages.PleaseWait);
                        _ = UpdateCustomButtonStateAsync(AppVpnState.Disconnecting);
                        AnimateReactorMorph(0.0f, 350);
                        SetAuraActive(false);
                        AnimateLoaderScale(0.35f, 400, Easing.CubicIn);
                        AnimateLoaderFade(0f, 350, Easing.CubicIn);
                        break;
                }
            }
            catch
            {
                // ignored
            }
        });
    }

    private void SetNeonState(string status, string btnText, AppVpnState state)
    {
        StatusLabel.Text = status;
        ConnectButtonText.Text = btnText;

        _ = UpdateCustomButtonStateAsync(state);

        switch (state)
        {
            case AppVpnState.Connected:
                {
                    UiAnimations.SetVpnConnectedColors(ConnectIcon, StatusLabel);
                    SetAuraActive(true);
                    var activeOv = ThemeManager.Instance?.ActiveTheme?.Vfx?.ActiveOverrides;
                    var accentColor = GetAppColor("Accent", s_cyanAccent);
                    if (!string.IsNullOrWhiteSpace(activeOv?.AccentColor) && Color.TryParse(activeOv.AccentColor, out var ovColor))
                    {
                        accentColor = ovColor;
                        StatusLabel.TextColor = ovColor;
                        ConnectIcon.IconColor = ovColor;
                    }

                    if (!CustomButtonImage.IsVisible && !CustomButtonAnimatedCanvas.IsVisible)
                    {
                        ConnectButtonCore.BackgroundColor = accentColor.WithAlpha(0.12f);
                        ConnectButtonCore.Stroke = accentColor;
                    }

                    var targetScale = DeviceInfo.Idiom == DeviceIdiom.Phone ? 1.05f : 1.12f;
                    AnimateLoaderScale(targetScale, 650, Easing.SpringOut);
                    break;
                }
            case AppVpnState.Error:
                {
                    UiAnimations.SetVpnDisconnectedColors(ConnectIcon, StatusLabel);
                    SetAuraActive(false);
                    var errColor = GetAppColor("Error", s_redDot);
                    var errDim = GetAppColor("ErrorDim", s_redBg);
                    ConnectIcon.IconColor = errColor;
                    StatusLabel.TextColor = errColor;
                    if (!CustomButtonImage.IsVisible && !CustomButtonAnimatedCanvas.IsVisible)
                    {
                        ConnectButtonCore.BackgroundColor = errDim;
                        ConnectButtonCore.Stroke = errColor;
                    }

                    break;
                }
            case AppVpnState.Connecting or AppVpnState.Reconnecting:
                {
                    if (!CustomButtonImage.IsVisible && !CustomButtonAnimatedCanvas.IsVisible)
                    {
                        ConnectButtonCore.ClearValue(BackgroundColorProperty);
                        ConnectButtonCore.ClearValue(Border.StrokeProperty);
                        ConnectButtonCore.SetDynamicResource(BackgroundColorProperty, "BgElevated");
                        ConnectButtonCore.SetDynamicResource(Border.StrokeProperty, "BorderMedium");
                    }

                    AnimateLoaderScale(1.0f, 500, Easing.SpringOut);
                    break;
                }
            default:
                {
                    UiAnimations.SetVpnDisconnectedColors(ConnectIcon, StatusLabel);
                    SetAuraActive(false);
                    if (!CustomButtonImage.IsVisible && !CustomButtonAnimatedCanvas.IsVisible)
                    {
                        ConnectButtonCore.ClearValue(BackgroundColorProperty);
                        ConnectButtonCore.ClearValue(Border.StrokeProperty);
                        ConnectButtonCore.SetDynamicResource(BackgroundColorProperty, "BgElevated");
                        ConnectButtonCore.SetDynamicResource(Border.StrokeProperty, "BorderMedium");
                    }

                    AnimateLoaderScale(1.0f, 500, Easing.SpringOut);
                    break;
                }
        }
    }

    //нажатие кнопки подключения и отключения vpn
    private async void OnConnectClickedAsync(object? sender, EventArgs? e)
    {
        try
        {
            if (_isBusy)
            {
                return;
            }

            ThemeAudioService.PlayClick();
            if (ParentPage is not null)
            {
                float bx;
                float by;
                if (e is TappedEventArgs te && te.GetPosition(ParentPage) is { } pos)
                {
                    bx = (float)pos.X;
                    by = (float)pos.Y;
                }
                else
                {
                    bx = (float)(ParentPage.Width * 0.5);
                    by = (float)(ParentPage.Height * 0.5);
                }

                ParentPage.TriggerParticleBurst(bx, by);
            }

            _isBusy = true;

            if (_vpnService.CurrentState is not (AppVpnState.Disconnected or AppVpnState.Error))
            {
                _ = ConnectButtonCore.BounceClickAsync();
                _ = Task.Run(async () =>
                {
                    try
                    {
                        _ = _apiService.StopVpnOnServerAsync();
                        await _vpnService.StopVpnAsync();
                    }
                    catch (Exception ex)
                    {
                        AppLogger.LogError($"[VPN STOP ERROR] {ex.Message}", ex);
                    }
                    finally
                    {
                        _isBusy = false;
                    }
                });
                return;
            }

            _lastErrorMessage = null;
            await ConnectButtonCore.BounceClickAsync();
            try
            {
#if ANDROID
                var isDisclosureAccepted = Preferences.Get("VpnDisclosureAccepted", false);
                if (!isDisclosureAccepted)
                {
                    var accepted = ParentPage is not null && await ParentPage.DisplayAlertAsync(
                        LocalizationService.Get("UiVpn_DisclosureTitle", "VPN Privacy & Usage"),
                        LocalizationService.Get(
                            "UiVpn_DisclosureBody",
                            "Obxodka uses Android VpnService to create a secure encrypted tunnel and protect your internet traffic.\n\n• We do not store browsing history, network logs, or personal data.\n• All traffic is transmitted in encrypted form.\n\nDo you agree to use the VPN connection for network protection?"),
                        LocalizationService.Get("UiDlg_Accept", "Accept"),
                        AccountMessages.ButtonCancel);

                    if (!accepted)
                    {
                        return;
                    }

                    Preferences.Set("VpnDisclosureAccepted", true);
                }
#endif

                if (!OctopusEngine.IsUplinkAvailable)
                {
                    await NeoAlert.ShowAsync(
                        LocalizationService.Get("UiVpn_NoNetworkTitle", "No network connection"),
                        LocalizationService.Get(
                            "UiVpn_NoNetworkBody",
                            "No internet access on device (Wi-Fi or network cable disconnected).\n\nPlease check your network connection and try again."),
                        LocalizationService.Get("UiDlg_GotIt", "Got it"));
                    return;
                }

                //быстрая проверка реального выхода в интернет (баланс тарифа, авторизация в wi-fi)
                var hasInternet = await OctopusEngine.VerifyPhysicalUplinkAsync(1200).ConfigureAwait(true);
                if (!hasInternet)
                {
                    await NeoAlert.ShowAsync(
                        LocalizationService.Get("UiVpn_NoInternetTitle", "No internet access"),
                        LocalizationService.Get(
                            "UiVpn_NoInternetBody",
                            "Device is connected to a network, but there is no internet access.\n\nYour data plan may have expired, Wi-Fi login may be required, or there is an ISP outage.\n\nCheck your connection and try again."),
                        LocalizationService.Get("UiDlg_GotIt", "Got it"));
                    return;
                }

                var auditResult = await PlatformServices.CertificateAudit.CheckCertificatesAsync();
                if (auditResult.HasUntrustedRoot)
                {
                    var platformInstructions = DeviceInfo.Platform == DevicePlatform.Android
                        ? LocalizationService.Get(
                            "UiVpn_CertHowToAndroid",
                            "How to remove:\n1. Open 'Trusted credentials' (or 'Credential storage') in settings.\n2. Switch to the 'User' tab.\n3. Tap the certificate and choose 'Remove'.")
                        : LocalizationService.Get(
                            "UiVpn_CertHowToWindows",
                            "How to remove:\n1. In the opened 'certmgr' window, expand 'Trusted Root Certification Authorities' -> 'Certificates'.\n2. Find the certificate, right-click -> 'Delete'.");

                    var openSettings = ParentPage is not null && await ParentPage.DisplayAlertAsync(
                        LocalizationService.Get("UiVpn_MitmTitle", "Interception certificate detected!"),
                        LocalizationService.Format(
                            "UiVpn_MitmBody",
                            "A third-party root certificate is installed on your device:\n\"{0}\"\n\nWARNING: Outside VPN this certificate lets carriers and third parties decrypt your HTTPS traffic, read messages, and intercept passwords.\n\n{1}\n\nOpen settings to remove it?",
                            auditResult.CertificateName,
                            platformInstructions),
                        LocalizationService.Get("UiDlg_OpenSettings", "Open settings"),
                        AccountMessages.ButtonCancel);

                    if (openSettings)
                    {
                        await PlatformServices.CertificateAudit.OpenCertificateSettingsAsync();
                    }

                    return;
                }

                if ((ParentPage?.RemainingSeconds ?? 0) <= 0)
                {
                    if (ParentPage is not null)
                    {
                        await ParentPage.DisplayAlertAsync(
                            AccountMessages.AttentionTitle,
                            LocalizationService.Get("UiVpn_NoAvailableTime", "No remaining time."),
                            AccountMessages.ButtonOk);
                    }

                    return;
                }

                var conflictingVpn = _vpnService.DetectConflictingVpn();
                if (!string.IsNullOrEmpty(conflictingVpn) && ParentPage is not null)
                {
                    var proceed = await ParentPage.DisplayAlertAsync(
                        LocalizationService.Get("UiVpn_ThirdPartyTitle", "Third-party VPN"),
                        LocalizationService.Format(
                            "UiVpn_ThirdPartyPrompt",
                            "Third-party VPN detected ({0}).\n\nIf you already turned it off, Obxodka will neutralize the leftover adapter and connect.\n\nContinue?",
                            conflictingVpn),
                        LocalizationService.Get("UiDlg_Continue", "Continue"),
                        AccountMessages.ButtonCancel);

                    if (!proceed)
                    {
                        return;
                    }
                }

                var session = await AuthManager.LoadSessionAsync();
                if (!AuthManager.HasValidVpnCredentials(session) || ApiService.IsUnauthorizedPending)
                {
                    AppLogger.LogWarning("[VPN CONNECT] Отсутствуют учётные данные или сертификат VPN — перевод на авторизацию.");
                    ResetDisconnectedVisualState();
                    if (!ApiService.IsUnauthorizedPending)
                    {
                        ParentPage?.RequestForceLogout(
                            LocalizationService.Get("UiVpn_CertMissingRelogin", "VPN certificate is missing. Please sign in again."));
                    }

                    return;
                }

                StartLoaderAnimation();
                ConnectButtonCore.IsEnabled = true;
                var accent = GetAppColor("Accent", s_cyanAccent);
                UpdateIpStatusDisplay(VpnStatusMessages.IpAcquiring, accent, accent);
                SetNeonState(
                    GetStatusTextForState(AppVpnState.Connecting, VpnStatusMessages.Connecting),
                    GetButtonTextForState(AppVpnState.Connecting, VpnStatusMessages.PleaseWait),
                    AppVpnState.Connecting);

                var preflightError = await Task.Run(_vpnService.RunNetworkPreflightAsync);
                if (!string.IsNullOrEmpty(preflightError))
                {
                    throw new InvalidOperationException(preflightError);
                }

                var (success, servers, _) = await _apiService.GetServersAsync();
                if ((!success || servers is null || servers.Count == 0) &&
                    !ApiService.IsUnauthorizedPending &&
                    AppConfig.ApiBaseUrl != AppConfig.DefaultApiBaseUrl)
                {
                    AppConfig.ApiBaseUrl = AppConfig.DefaultApiBaseUrl;
                    (success, servers, _) = await _apiService.GetServersAsync();
                }

                if (ApiService.IsUnauthorizedPending || !AuthManager.HasValidVpnCredentials(await AuthManager.LoadSessionAsync()))
                {
                    ResetDisconnectedVisualState();
                    return;
                }

                if ((!success || servers is null || servers.Count == 0) && _cachedServers.Count > 0)
                {
                    servers = _cachedServers;
                }

                if (servers is null || servers.Count == 0)
                {
                    throw new InvalidOperationException(
                        LocalizationService.Get(
                            "UiVpn_ServerListFailedRetry",
                            "Failed to fetch server list. Check internet and tap START to retry."));
                }

                _cachedServers = servers;

                VpnServerDto targetServer;
                if (_selectedServer is not null && servers.Any(s => s.Ip == _selectedServer.Ip))
                {
                    targetServer = servers.First(s => s.Ip == _selectedServer.Ip);
                }
                else
                {
                    targetServer = servers[0];
                    _selectedServer = targetServer;
                    UpdateSelectedServerDisplay();
                }

                List<VpnServerDto> orderedCandidates =
                [
                    targetServer,
                    .. servers.Where(s => s.Ip != targetServer.Ip)
                ];

                var directCertHash = orderedCandidates
                    .Select(s => s.CertHash)
                    .FirstOrDefault(h => !string.IsNullOrWhiteSpace(h));
                if (!string.IsNullOrWhiteSpace(directCertHash))
                {
                    OctopusEngine.DirectOriginCertHash = directCertHash;
                }
                else if (string.IsNullOrWhiteSpace(OctopusEngine.DirectOriginCertHash))
                {
                    var (successHash, hashData, _) = await _apiService.GetCertHashAsync();
                    if (successHash && hashData is not null && !string.IsNullOrEmpty(hashData.Hash))
                    {
                        OctopusEngine.DirectOriginCertHash = hashData.Hash;
                    }
                }

                var isShieldNode = SniEngine.ConfigureServerSecurity(targetServer, out _);
                if (!isShieldNode && string.IsNullOrWhiteSpace(OctopusEngine.DynamicSslPublicKeyHash) &&
                    !string.IsNullOrWhiteSpace(OctopusEngine.DirectOriginCertHash))
                {
                    OctopusEngine.DynamicSslPublicKeyHash = OctopusEngine.DirectOriginCertHash;
                }

                UpdateActiveNode();

                AppLogger.Log(
                    $"[VPN-TARGET] User initiated connect to: {targetServer.Location} ({targetServer.Ip}:{targetServer.Port}) | Role: {targetServer.Role ?? "worker"} | Provider: {targetServer.Provider} | Flag: {targetServer.Flag}");
                await Task.Run(async () => await _vpnService.StartVpnAsync(targetServer.Ip, targetServer.Port, orderedCandidates));
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[VPN CONNECT ERROR] {ex.Message}", ex);
                ResetDisconnectedVisualState();
                var friendlyMsg = ex is SocketException or InvalidOperationException
                    ? ex.Message
                    : LocalizationService.Get("UiVpn_GenericToggleError", "An error occurred while connecting or disconnecting");
                var logHint = !string.IsNullOrEmpty(AppLogger.LogFilePath)
                    ? LocalizationService.Format("UiVpn_LogSavedHint", "\n\nDetailed log saved to:\n{0}", AppLogger.LogFilePath)
                    : "";
                await NeoAlert.ShowAsync(VpnStatusMessages.DefaultConnectionError, $"{friendlyMsg}{logHint}");
            }
            finally
            {
                _isBusy = false;
            }
        }
        catch
        {
            // ignored
        }
    }

    //сброс визуального состояния кнопки и статусов в отключенный режим
    private void ResetDisconnectedVisualState()
    {
        StopLoaderAnimation();
        ConnectButtonCore.IsEnabled = true;
        var muted = GetAppColor("TextMuted", s_grayText);
        UpdateIpStatusDisplay(VpnStatusMessages.IpNotAssigned, muted, muted);
        SetNeonState(
            GetStatusTextForState(AppVpnState.Disconnected, VpnStatusMessages.Disconnected),
            GetButtonTextForState(AppVpnState.Disconnected, VpnStatusMessages.StartAction),
            AppVpnState.Disconnected);
    }
}
