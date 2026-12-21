namespace obxodka.Pages.Settings;

public sealed partial class SplitView
{
    private void OnRefreshSplitRoutesClicked(object? sender, EventArgs e)
    {
#if WINDOWS
        ThemeAudioService.PlayClick();
        if (IsSplitEditingAllowed)
        {
            AppManager.SyncPolicyFromPreferences();
        }

        UpdateWindowsDynamicRouteCounter();
#endif
    }

    private void OnAddCustomRuleClicked(object? sender, EventArgs e)
    {
#if WINDOWS
        if (!IsSplitEditingAllowed)
        {
            _ = _parent.DisplayAlertAsync(AccountMessages.AttentionTitle, SettingsMessages.VpnDisconnectRequired,
                AccountMessages.ButtonOk);
            return;
        }

        var raw = CustomRuleEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return;
        }

        if (SplitTunnelPolicy.IsProtectedObxodkaEntry(raw))
        {
            _ = ShowSplitErrorAsync(LocalizationService.Get("UiSplit_CannotExcludeDomain", "Cannot add Obxodka domains or resources to the bypass list."));
            return;
        }

        var normalized = SplitTunnelPolicy.NormalizeRuleEntry(raw);
        if (SplitTunnelPolicy.IsProtectedObxodkaEntry(normalized))
        {
            _ = ShowSplitErrorAsync(LocalizationService.Get("UiSplit_CannotExcludeDomain", "Cannot add Obxodka domains or resources to the bypass list."));
            return;
        }

        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length < 3 ||
            !normalized.Contains('.') && !IPAddress.TryParse(normalized, out _))
        {
            _ = ShowSplitErrorAsync(LocalizationService.Get("UiSplit_InvalidDomainHint", "Enter a valid domain (e.g., mybank.ru) or IPv4."));
            return;
        }

        ThemeAudioService.PlayClick();
        var current = AppManager.GetCustomRules();
        if (!current.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            current.Add(normalized);
            AppManager.SaveCustomRules(current);
        }

        CustomRuleEntry.Text = string.Empty;
        RenderCustomRulesChips();
        UpdateWindowsDynamicRouteCounter();
#endif
    }
#if WINDOWS
    private void OnWindowsRoutesUpdated()
    {
        var token = ReplaceCtsToken(ref _routesDebounceCts);

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(220, token).ConfigureAwait(false);
                if (!token.IsCancellationRequested)
                {
                    MainThread.BeginInvokeOnMainThread(UpdateWindowsDynamicRouteCounter);
                }
            }
            catch
            {
                // ignored
            }
        }, token);
    }

    private void LoadWindowsSitesAndPresetsState()
    {
        RenderCustomRulesChips();
        UpdateWindowsDynamicRouteCounter();
    }

    private void UpdateWindowsDynamicRouteCounter()
    {
        var isWin = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);
        var count = isWin ? WindowsSplitTunnelEngine.ActiveRouteCount : 0;
        var syncedCount = isWin
            ? WindowsSplitTunnelEngine.Policy.SyncedRuDomainsCount
            : SplitTunnelRuleManager.CachedDomainsSnapshot.Count;
        var rulesCount = AppManager.GetCustomRules().Count;
        var totalConfigured = rulesCount + (syncedCount > 0 ? 1 : 0);

        TabModeSitesLabel.Text = totalConfigured > 0
            ? LocalizationService.Format("UiSplit_TabSitesCount", "Sites & RU Services ({0})", totalConfigured)
            : LocalizationService.Get("UiSplit_TabSites", "Sites & RU Services");
        ActiveDynamicRoutesLabel.Text = count > 0
            ? LocalizationService.Format("UiSplit_RoutesCount", "{0} routes", count)
            : LocalizationService.Get("UiDlg_DoneReady", "Ready");
        RuAutoBypassSummaryLabel?.Text = syncedCount > 0
            ? LocalizationService.Format("UiSplit_RuSubnetsSynced", "ru_subnets.bin (7,416 RU subnets) • .RU/.РФ/.SU • +{0} category-ru domains", syncedCount)
            : LocalizationService.Get("UiSplit_RuSubnetsDefault", "ru_subnets.bin (7,416 RU subnets) • all .RU, .РФ, .SU & .YANDEX");

        RenderActiveBypassRoutesChips();
    }

    private void RenderActiveBypassRoutesChips()
    {
        if (ActiveRoutesFlexLayout is null || ActiveRoutesEmptyLabel is null || !IsVisible || !_isSitesTabActive)
        {
            return;
        }

        ActiveRoutesFlexLayout.Children.Clear();
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
        {
            ActiveRoutesEmptyLabel.IsVisible = true;
            ActiveRoutesFlexLayout.IsVisible = false;
            return;
        }

        var routes = WindowsSplitTunnelEngine.ActiveBypassRoutes;
        if (routes.Count == 0)
        {
            var isConnected = _parent.VpnService.CurrentState == AppVpnState.Connected;
            ActiveRoutesEmptyLabel.Text = isConnected
                ? LocalizationService.Get(
                    "UiSplit_RoutesWaiting",
                    "Waiting for traffic: routes are added instantly when accessing selected sites or apps.")
                : LocalizationService.Get(
                    "UiSplit_RoutesHint",
                    "Routes appear automatically when VPN is connected and selected sites or apps are opened.");
            ActiveRoutesEmptyLabel.IsVisible = true;
            ActiveRoutesFlexLayout.IsVisible = false;
            return;
        }

        ActiveRoutesEmptyLabel.IsVisible = false;
        ActiveRoutesFlexLayout.IsVisible = true;

        const int maxVisibleChips = 28;
        var displayed = routes.Take(maxVisibleChips).ToList();

        foreach (var (ip, reason) in displayed)
        {
            var chip = new Border
            {
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(9, 5),
                BackgroundColor = InactiveChipBg,
                Stroke = InactiveChipStroke,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = 10
                }
            };

            var row = new HorizontalStackLayout
            {
                Spacing = 5,
                VerticalOptions = LayoutOptions.Center
            };

            var isExe = reason.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            row.Children.Add(new MauiIcon
            {
                Icon = isExe ? FluentIcons.Apps16 : FluentIcons.ArrowRouting20,
                IconColor = ActiveChipBright,
                IconSize = 13,
                VerticalOptions = LayoutOptions.Center
            });

            var text = string.Equals(reason, ip, StringComparison.OrdinalIgnoreCase)
                ? ip
                : $"{reason} ({ip})";

            var lbl = new Label
            {
                Text = text,
                FontSize = 11,
                TextColor = InactiveChipText,
                VerticalOptions = LayoutOptions.Center
            };
            lbl.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
            row.Children.Add(lbl);

            chip.Content = row;
            ActiveRoutesFlexLayout.Children.Add(chip);
        }

        if (routes.Count <= maxVisibleChips)
        {
            return;
        }

        var moreChip = new Border
        {
            Margin = new Thickness(0, 0, 6, 6),
            Padding = new Thickness(9, 5),
            BackgroundColor = ActiveChipBg,
            Stroke = ActiveChipColor,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = 10
            }
        };

        var moreLbl = new Label
        {
            Text = LocalizationService.Format("UiSplit_MoreChips", "+{0} more", routes.Count - maxVisibleChips),
            FontSize = 11,
            TextColor = ActiveChipBright,
            VerticalOptions = LayoutOptions.Center
        };
        moreLbl.SetDynamicResource(Label.FontFamilyProperty, "AppFontBold");
        moreChip.Content = moreLbl;
        ActiveRoutesFlexLayout.Children.Add(moreChip);
    }

    private void RenderCustomRulesChips()
    {
        CustomRulesFlexLayout.Children.Clear();
        var rules = AppManager.GetCustomRules();

        if (rules.Count == 0)
        {
            CustomRulesEmptyLabel.IsVisible = true;
            CustomRulesFlexLayout.IsVisible = false;
            return;
        }

        CustomRulesEmptyLabel.IsVisible = false;
        CustomRulesFlexLayout.IsVisible = true;

        foreach (var rule in rules)
        {
            var chip = new Border
            {
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(10, 6, 8, 6),
                BackgroundColor = ActiveChipBg,
                Stroke = ActiveChipColor,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = 14
                }
            };

            var row = new HorizontalStackLayout
            {
                Spacing = 6,
                VerticalOptions = LayoutOptions.Center
            };

            var isIp = IPAddress.TryParse(rule, out _);
            row.Children.Add(new MauiIcon
            {
                Icon = isIp ? FluentIcons.Server20 : FluentIcons.Globe16,
                IconColor = ActiveChipBright,
                IconSize = 14,
                VerticalOptions = LayoutOptions.Center
            });

            var lbl = new Label
            {
                Text = rule,
                FontSize = 12,
                TextColor = ActiveChipBright,
                VerticalOptions = LayoutOptions.Center
            };
            lbl.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
            row.Children.Add(lbl);

            var removeBtn = new Border
            {
                Padding = new Thickness(2),
                BackgroundColor = Colors.Transparent,
                StrokeThickness = 0,
                VerticalOptions = LayoutOptions.Center,
                Content = new MauiIcon
                {
                    Icon = FluentIcons.Dismiss16,
                    IconColor = ErrorColor,
                    IconSize = 14
                }
            };

            var targetRule = rule;
            removeBtn.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    if (!IsSplitEditingAllowed)
                    {
                        _ = _parent.DisplayAlertAsync(AccountMessages.AttentionTitle, SettingsMessages.VpnDisconnectRequired,
                            AccountMessages.ButtonOk);
                        return;
                    }

                    ThemeAudioService.PlayClick();
                    var list = AppManager.GetCustomRules();
                    _ = list.RemoveAll(r => r.Equals(targetRule, StringComparison.OrdinalIgnoreCase));
                    AppManager.SaveCustomRules(list);
                    RenderCustomRulesChips();
                    UpdateWindowsDynamicRouteCounter();
                })
            });

            row.Children.Add(removeBtn);
            chip.Content = row;
            CustomRulesFlexLayout.Children.Add(chip);
        }
    }
#endif
}
