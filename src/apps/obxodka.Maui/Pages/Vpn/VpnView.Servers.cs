namespace obxodka.Pages.Vpn;

//управление выбором серверов, пингами, модальным окном и hot-swap
public sealed partial class VpnView
{
    //признак выполняющегося горячего переключения сервера
    private bool _isHotSwapping;

    //флаг активности модального окна выбора серверов
    public bool IsServerModalOpen => ServerModalOverlay?.IsVisible == true;

    //получение флага страны сервера
    private static string GetServerFlag(VpnServerDto server) =>
        !string.IsNullOrWhiteSpace(server.Flag) ? server.Flag : "";

    //получение провайдера сервера
    private static string GetServerProvider(VpnServerDto server) =>
        !string.IsNullOrWhiteSpace(server.Provider) ? server.Provider : "Vultr";

    //получение роли узла
    private static string GetServerRole(VpnServerDto server) =>
        string.Equals(server.Role, "shield", StringComparison.OrdinalIgnoreCase) ? "Shield" :
        string.Equals(server.Role, "main", StringComparison.OrdinalIgnoreCase) ? "Main" : "Worker";

    //получение текста статуса подключения с учетом темы и локализации
    private static string GetStatusTextForState(AppVpnState state, string fallback)
    {
        var manifest = ThemeManager.Instance?.ActiveTheme;
        return state switch
        {
            AppVpnState.Disconnected => ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.Disconnected, fallback),
            AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Disconnecting =>
                ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.Connecting, fallback),
            AppVpnState.Connected => ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.Connected, fallback),
            AppVpnState.Error => ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.Error, fallback),
            _ => fallback
        };
    }

    //получение текста кнопки с учетом темы и локализации
    private static string GetButtonTextForState(AppVpnState state, string fallback)
    {
        var manifest = ThemeManager.Instance?.ActiveTheme;
        return state switch
        {
            AppVpnState.Disconnected => ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.ButtonIdle, fallback),
            AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Disconnecting =>
                ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.ButtonConnecting, fallback),
            AppVpnState.Connected => ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.ButtonConnected, fallback),
            AppVpnState.Error => ThemeLocalizationHelper.ResolveStatusField(manifest, st => st.ButtonIdle, fallback),
            _ => fallback
        };
    }

    //загрузка сохраненного выбора локации из настроек
    private void LoadSavedServerSelection()
    {
        var cachedJson = Preferences.Get(AppPreferenceKeys.CachedClusterServersJson, string.Empty);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                var cached = JsonSerializer.Deserialize(cachedJson, AppJsonContext.Default.ListVpnServerDto);
                if (cached is { Count: > 0 })
                {
                    _cachedServers = cached;
                }
            }
            catch
            {
                // ignored
            }
        }

        var savedIp = Preferences.Get("selected_server_ip", string.Empty);
        if (!string.IsNullOrEmpty(savedIp) && _cachedServers.Any(s => s.Ip == savedIp))
        {
            _selectedServer = _cachedServers.First(s => s.Ip == savedIp);
        }
        else if (_cachedServers.Count > 0)
        {
            _selectedServer = _cachedServers[0];
        }

        UpdateSelectedServerDisplay();
    }

    //обновление плашки выбранного сервера в интерфейсе
    private void UpdateSelectedServerDisplay()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (SelectedServerFlagLabel is null || SelectedServerLocationLabel is null || SelectedServerProviderLabel is null ||
                SelectedServerFlagImage is null)
            {
                return;
            }

            var flagEmoji = _selectedServer != null ? GetServerFlag(_selectedServer) : "";

#if WINDOWS
            var flagUrl = FlagHelper.GetFlagImageUrl(flagEmoji);
            if (!string.IsNullOrEmpty(flagUrl))
            {
                SelectedServerFlagImage.Source = new UriImageSource
                {
                    Uri = new Uri(flagUrl),
                    CachingEnabled = true,
                    CacheValidity = TimeSpan.FromDays(30)
                };
                SelectedServerFlagImage.IsVisible = true;
                SelectedServerFlagLabel.IsVisible = false;
            }
            else
            {
                SelectedServerFlagLabel.Text = flagEmoji;
                SelectedServerFlagLabel.IsVisible = true;
                SelectedServerFlagImage.IsVisible = false;
            }
#else
            SelectedServerFlagLabel.Text = flagEmoji;
            SelectedServerFlagLabel.IsVisible = true;
            SelectedServerFlagImage.IsVisible = false;
#endif

            if (_selectedServer is null)
            {
                SelectedServerLocationLabel.Text = LocalizationService.Get("UiVpn_SelectServerFallback", "Choose a server");
                SelectedServerProviderLabel.Text = LocalizationService.Get("UiVpn_TapToRefresh", "Tap to refresh");
                SelectedServerLatencyLabel.Text = "--";
                return;
            }

            SelectedServerLocationLabel.Text = ServerLocationFormatter.Format(_selectedServer);
            SelectedServerProviderLabel.Text = $"{GetServerProvider(_selectedServer)} • {GetServerRole(_selectedServer)}";
            SelectedServerLatencyLabel.Text = _serverPings.TryGetValue(_selectedServer.Ip, out var pingMs)
                ? $"{pingMs} ms"
                : LocalizationService.Get("UiVpn_ServerOnline", "Online");
        });
    }

    //запрос актуального списка серверов с api
    private async Task RefreshServerListAsync()
    {
        try
        {
            var (success, servers, _) = await _apiService.GetServersAsync();
            if (success && servers is { Count: > 0 })
            {
                _cachedServers = servers;
                try
                {
                    Preferences.Set(AppPreferenceKeys.CachedClusterServersJson,
                        JsonSerializer.Serialize<List<VpnServerDto>>(servers, AppJsonContext.Default.ListVpnServerDto));
                }
                catch
                {
                    // ignored
                }
            }

            if (_selectedServer is null && _cachedServers.Count > 0)
            {
                _selectedServer = _cachedServers[0];
            }
            else if (_selectedServer is not null && _cachedServers.Any(s => s.Ip == _selectedServer.Ip))
            {
                _selectedServer = _cachedServers.First(s => s.Ip == _selectedServer.Ip);
            }

            UpdateSelectedServerDisplay();
            PopulateServerList();
            StartBackgroundPingForCachedServers();
        }
        catch
        {
            // ignored
        }
    }

    //фоновый опрос задержки доступных серверов
    private async Task PingCachedServersAsync(IReadOnlyList<VpnServerDto> servers)
    {
        var tasks = servers.Select<VpnServerDto, Task>(async s =>
        {
            var sw = Stopwatch.StartNew();
            try
            {
                using var cts = new CancellationTokenSource(2500);
                using var client = new TcpClient();
                await client.ConnectAsync(s.Ip, s.Port > 0 ? s.Port : 443, cts.Token).AsTask();
                sw.Stop();
                _serverPings[s.Ip] = sw.ElapsedMilliseconds;
            }
            catch
            {
                sw.Stop();
            }
        });

        await Task.WhenAll(tasks);
        UpdateSelectedServerDisplay();
        PopulateServerList();
    }

    //построение карточек серверов в карусели и списке
    private void PopulateServerList()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (ServerItemsContainer is null)
            {
                return;
            }

            var bgSurface = GetAppColor("BgSurface", Color.FromArgb("#161622"));
            var bgElevated = GetAppColor("BgElevated", Color.FromArgb("#202030"));
            var borderMedium = GetAppColor("BorderMedium", Color.FromArgb("#363650"));
            var textPrimary = GetAppColor("TextPrimary", Colors.White);
            var primaryColor = GetAppColor("Primary", Color.FromArgb("#7C3AED"));
            var primaryBright = GetAppColor("PrimaryBright", Color.FromArgb("#9F6FF0"));
            var primaryDim = GetAppColor("PrimaryDim", Color.FromArgb("#267C3AED"));
            var accentColor = GetAppColor("Accent", Color.FromArgb("#00E5FF"));
            var accentDim = GetAppColor("AccentDim", Color.FromArgb("#1A00E5FF"));
            var successColor = GetAppColor("Success", Color.FromArgb("#10B981"));

            ServerItemsContainer.Children.Clear();
            if (_cachedServers.Count == 0)
            {
                var retryCard = new Border
                {
                    Padding = new Thickness(14, 18),
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(14)
                    },
                    StrokeThickness = 1.0,
                    BackgroundColor = bgSurface,
                    Stroke = borderMedium
                };

                var retryStack = new VerticalStackLayout
                {
                    Spacing = 6,
                    HorizontalOptions = LayoutOptions.Center
                };

                var retryLabel = new Label
                {
                    Text = LocalizationService.Get("UiVpn_ServerListEmpty", "Server list is empty"),
                    FontSize = 13,
                    TextColor = textPrimary,
                    HorizontalTextAlignment = TextAlignment.Center
                };
                retryLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontBold");
                retryStack.Children.Add(retryLabel);

                var retrySubLabel = new Label
                {
                    Text = LocalizationService.Get("UiVpn_TapToRefresh", "Tap to refresh"),
                    FontSize = 11,
                    TextColor = accentColor,
                    HorizontalTextAlignment = TextAlignment.Center
                };
                retrySubLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
                retryStack.Children.Add(retrySubLabel);

                retryCard.Content = retryStack;

                var retryTap = new TapGestureRecognizer();
                retryTap.Tapped += async (s, e) =>
                {
                    ThemeAudioService.PlayClick();
                    _ = retryCard.BounceClickAsync();
                    await RefreshServerListAsync();
                };
                retryCard.GestureRecognizers.Add(retryTap);

                ServerItemsContainer.Children.Add(retryCard);
                return;
            }

            var currentSelectedIp = _selectedServer?.Ip ?? (_cachedServers.Count > 0 ? _cachedServers[0].Ip : string.Empty);

            var cardCornerRadius = Application.Current?.Resources.TryGetValue("CardCornerRadius", out var cr) == true &&
                                   cr is CornerRadius themeCr
                ? themeCr
                : new CornerRadius(14);

            foreach (var server in _cachedServers)
            {
                var isSelected = string.Equals(server.Ip, currentSelectedIp, StringComparison.OrdinalIgnoreCase);

                var card = new Border
                {
                    HorizontalOptions = LayoutOptions.Fill,
                    Padding = new Thickness(14, 10),
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = cardCornerRadius
                    },
                    StrokeThickness = isSelected ? 1.5 : 1.0,
                    BackgroundColor = isSelected ? bgElevated : bgSurface,
                    Stroke = isSelected ? primaryColor : borderMedium
                };

                var grid = new Grid
                {
                    HorizontalOptions = LayoutOptions.Fill,
                    ColumnDefinitions =
                    [
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    ],
                    ColumnSpacing = 12,
                    VerticalOptions = LayoutOptions.Center
                };

                var flagEmoji = GetServerFlag(server);

                var flagBorder = new Border
                {
                    WidthRequest = 28,
                    HeightRequest = 19,
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(3)
                    },
                    StrokeThickness = 0.8,
                    Stroke = borderMedium,
                    VerticalOptions = LayoutOptions.Center
                };

                var flagGrid = new Grid();

#if WINDOWS
                var flagUrl = FlagHelper.GetFlagImageUrl(flagEmoji);
                if (!string.IsNullOrEmpty(flagUrl))
                {
                    var flagImage = new Image
                    {
                        Aspect = Aspect.AspectFill,
                        Source = new UriImageSource
                        {
                            Uri = new Uri(flagUrl),
                            CachingEnabled = true,
                            CacheValidity = TimeSpan.FromDays(30)
                        }
                    };
                    flagGrid.Children.Add(flagImage);
                }
                else
                {
                    var flagFallback = new Label
                    {
                        Text = flagEmoji,
                        FontSize = 14,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center
                    };
                    flagGrid.Children.Add(flagFallback);
                }
#else
                var flagLabel = new Label
                {
                    Text = flagEmoji,
                    FontSize = 18,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, -2, 0, 0)
                };
                flagGrid.Children.Add(flagLabel);
#endif
                flagBorder.Content = flagGrid;
                grid.Add(flagBorder, 0);

                var infoStack = new VerticalStackLayout
                {
                    HorizontalOptions = LayoutOptions.Fill,
                    Spacing = 3,
                    VerticalOptions = LayoutOptions.Center
                };

                var nameLabel = new Label
                {
                    Text = ServerLocationFormatter.Format(server),
                    FontSize = 13,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    MaxLines = 1,
                    TextColor = textPrimary
                };
                nameLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontBold");
                infoStack.Children.Add(nameLabel);

                var badgeStack = new HorizontalStackLayout
                {
                    Spacing = 6,
                    VerticalOptions = LayoutOptions.Center
                };

                var providerBadge = new Border
                {
                    Padding = new Thickness(5, 1),
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(4)
                    },
                    StrokeThickness = 0.6,
                    BackgroundColor = accentDim,
                    Stroke = accentColor
                };

                var providerLabel = new Label
                {
                    Text = GetServerProvider(server),
                    FontSize = 9,
                    TextColor = accentColor
                };
                providerLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
                providerBadge.Content = providerLabel;
                badgeStack.Children.Add(providerBadge);

                var isShieldRole = string.Equals(server.Role, "shield", StringComparison.OrdinalIgnoreCase);
                var isMainRole = string.Equals(server.Role, "main", StringComparison.OrdinalIgnoreCase);
                var isHighlightRole = isShieldRole || isMainRole;
                var roleBadge = new Border
                {
                    Padding = new Thickness(5, 1),
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(4)
                    },
                    StrokeThickness = 0.6,
                    BackgroundColor = isHighlightRole ? primaryDim : accentDim,
                    Stroke = isHighlightRole ? primaryBright : accentColor
                };

                var roleLabel = new Label
                {
                    Text = GetServerRole(server),
                    FontSize = 9,
                    TextColor = isHighlightRole ? primaryBright : accentColor
                };
                roleLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
                roleBadge.Content = roleLabel;
                badgeStack.Children.Add(roleBadge);

                var pingDot = new BoxView
                {
                    WidthRequest = 5,
                    HeightRequest = 5,
                    CornerRadius = 2.5,
                    VerticalOptions = LayoutOptions.Center,
                    Color = successColor
                };
                badgeStack.Children.Add(pingDot);

                var pingText = _serverPings.TryGetValue(server.Ip, out var pingMs)
                    ? $"{pingMs} ms"
                    : LocalizationService.Get("UiVpn_ServerOnline", "Online");
                var pingLabel = new Label
                {
                    Text = pingText,
                    FontSize = 10,
                    TextColor = successColor,
                    VerticalOptions = LayoutOptions.Center
                };
                pingLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
                badgeStack.Children.Add(pingLabel);

                infoStack.Children.Add(badgeStack);
                grid.Add(infoStack, 1);

                var statusIcon = new MauiIcon
                {
                    Icon = isSelected ? FluentIcons.Checkmark24 : FluentIcons.Circle24,
                    IconColor = isSelected ? successColor : borderMedium,
                    IconSize = isSelected ? 20 : 18,
                    VerticalOptions = LayoutOptions.Center
                };
                grid.Add(statusIcon, 2);

                card.Content = grid;

                var tap = new TapGestureRecognizer();
                tap.Tapped += async (s, e) =>
                {
                    if (_isBusy || _vpnService.CurrentState is AppVpnState.Connecting or AppVpnState.Reconnecting
                            or AppVpnState.Disconnecting)
                    {
                        return;
                    }

                    ThemeAudioService.PlayClick();
                    _ = card.BounceClickAsync();
                    var wasConnected = _vpnService.CurrentState == AppVpnState.Connected;
                    _selectedServer = server;
                    Preferences.Set("selected_server_ip", server.Ip);
                    Preferences.Set("selected_server_location", server.Location);
                    Preferences.Set("selected_server_provider", GetServerProvider(server));
                    Preferences.Set("selected_server_flag", GetServerFlag(server));
                    if (!string.IsNullOrEmpty(server.Role))
                    {
                        Preferences.Set("selected_server_role", server.Role);
                    }

                    if (!string.IsNullOrEmpty(server.CertHash))
                    {
                        Preferences.Set("selected_server_cert_hash", server.CertHash);
                    }

                    UpdateSelectedServerDisplay();
                    await CloseServerModalAsync();

                    if (wasConnected)
                    {
                        await SwitchServerHotSwapAsync(server);
                    }
                };
                card.GestureRecognizers.Add(tap);

                ServerItemsContainer.Children.Add(card);
            }
        });
    }

    //бесшовное переключение сервера на лету без полного разрыва
    private async Task SwitchServerHotSwapAsync(VpnServerDto newServer)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        _isHotSwapping = true;
        try
        {
            StartLoaderAnimation();
            ConnectButtonCore.IsEnabled = false;
            var accent = GetAppColor("Accent", s_cyanAccent);
            UpdateIpStatusDisplay(LocalizationService.Get("UiVpn_Switching", "Switching..."), accent, accent);
            SetNeonState(
                GetStatusTextForState(AppVpnState.Connecting, LocalizationService.Get("UiVpn_SwitchingServer", "Switching server...")),
                GetButtonTextForState(AppVpnState.Connecting, VpnStatusMessages.PleaseWait),
                AppVpnState.Connecting);

            await _vpnService.StopVpnAsync();

            var session = await AuthManager.LoadSessionAsync();
            if (!AuthManager.HasValidVpnCredentials(session) || ApiService.IsUnauthorizedPending)
            {
                ResetDisconnectedVisualState();
                if (!ApiService.IsUnauthorizedPending)
                {
                    ParentPage?.RequestForceLogout(
                        LocalizationService.Get("UiVpn_CertMissingRelogin", "VPN certificate is missing. Please sign in again."));
                }

                return;
            }

            List<VpnServerDto> orderedCandidates =
            [
                newServer,
                .. _cachedServers.Where(s => s.Ip != newServer.Ip)
            ];

            _ = SniEngine.ConfigureServerSecurity(newServer, out _);
            UpdateActiveNode();

            AppLogger.Log($"[HOT-SWAP] Seamlessly switching to server: {newServer.Location} ({newServer.Ip}:{newServer.Port})");
            await Task.Run(async () => await _vpnService.StartVpnAsync(newServer.Ip, newServer.Port, orderedCandidates));
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"[HOT-SWAP ERROR] {ex.Message}", ex);
            StopLoaderAnimation();
            ConnectButtonCore.IsEnabled = true;
            var muted = GetAppColor("TextMuted", s_grayText);
            UpdateIpStatusDisplay(VpnStatusMessages.IpNotAssigned, muted, muted);
            SetNeonState(
                GetStatusTextForState(AppVpnState.Disconnected, VpnStatusMessages.Disconnected),
                GetButtonTextForState(AppVpnState.Disconnected, VpnStatusMessages.StartAction),
                AppVpnState.Disconnected);
            if (ParentPage is not null)
            {
                await ParentPage.DisplayAlertAsync(
                    LocalizationService.Get("UiVpn_SwitchServerTitle", "Switch server"),
                    LocalizationService.Format("UiVpn_SwitchServerFailed", "Failed to switch server: {0}", ex.Message),
                    AccountMessages.ButtonOk);
            }
        }
        finally
        {
            _isHotSwapping = false;
            _isBusy = false;
        }
    }

    //запуск фонового замера пинга по безопасному снимку текущего списка серверов
    private void StartBackgroundPingForCachedServers()
    {
        if (_cachedServers.Count == 0)
        {
            return;
        }

        List<VpnServerDto> serversSnapshot = [.. _cachedServers];
        _ = Task.Run(() => PingCachedServersAsync(serversSnapshot));
    }

    //открытие модального окна выбора локации
    private async Task OpenServerModalAsync()
    {
        if (_isBusy || _vpnService.CurrentState is AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Disconnecting)
        {
            return;
        }

        if (_cachedServers.Count == 0)
        {
            await RefreshServerListAsync();
        }
        else
        {
            PopulateServerList();
            StartBackgroundPingForCachedServers();
        }

        _ = ParentPage?.SetSidebarDimmedAsync(true);
        ServerModalOverlay.IsVisible = true;
        ServerModalOverlay.InputTransparent = false;
        ServerModalCard.Scale = 0.95;
        ServerModalCard.Opacity = 0.0;

        _ = ServerModalOverlay.FadeToAsync(1.0, 200, Easing.CubicOut);
        _ = ServerModalCard.FadeToAsync(1.0, 200, Easing.CubicOut);
        _ = await ServerModalCard.ScaleToAsync(1.0, 250, Easing.CubicOut);
    }

    //закрытие модального окна выбора локации
    public async Task CloseServerModalAsync()
    {
        ServerModalOverlay.InputTransparent = true;
        _ = ParentPage?.SetSidebarDimmedAsync(false);
        _ = ServerModalCard.ScaleToAsync(0.95, 180, Easing.CubicIn);
        _ = ServerModalCard.FadeToAsync(0.0, 180, Easing.CubicIn);
        _ = await ServerModalOverlay.FadeToAsync(0.0, 180, Easing.CubicIn);
        ServerModalOverlay.IsVisible = false;
    }

    //клик по затемненному фону для закрытия модалки
    private void OnServerModalBackdropTapped(object? sender, EventArgs e)
    {
        ThemeAudioService.PlayClick();
        _ = CloseServerModalAsync();
    }

    //нажатие кнопки закрытия модального окна
    private void OnCloseServerModalClicked(object? sender, EventArgs e)
    {
        ThemeAudioService.PlayClick();
        _ = CloseServerModalAsync();
    }

    //ручное обновление списка серверов по кнопке
    private async void OnRefreshServersClickedAsync(object? sender, EventArgs e)
    {
        try
        {
            ThemeAudioService.PlayClick();
            if (sender is VisualElement ve)
            {
                _ = ve.BounceClickAsync();
            }

            await RefreshServerListAsync();
        }
        catch
        {
            // ignored
        }
    }

    //клик по карточке выбора сервера для открытия модалки
    private async void OnServerSelectorTappedAsync(object? sender, EventArgs e)
    {
        try
        {
            if (_isBusy || _vpnService.CurrentState is AppVpnState.Connecting or AppVpnState.Reconnecting or AppVpnState.Disconnecting)
            {
                return;
            }

            ThemeAudioService.PlayClick();
            if (ServerSelectorButton is not null)
            {
                _ = ServerSelectorButton.BounceClickAsync();
            }

            await OpenServerModalAsync();
        }
        catch
        {
            // ignored
        }
    }
}
