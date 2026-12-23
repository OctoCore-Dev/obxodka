using Microsoft.Maui.Layouts;

namespace obxodka.Pages.Store;

public sealed partial class ThemeStoreView
{
    private static ImageSource ResolveCardIconSource(ThemeCardModel model) =>
        !string.IsNullOrEmpty(model.LocalIconPath) && File.Exists(model.LocalIconPath)
            ? LoadLocalImage(model.LocalIconPath)
            : !string.IsNullOrEmpty(model.RemoteIconUrl) &&
              Uri.TryCreate(ThemeManager.ToMirrorUrl(model.RemoteIconUrl), UriKind.Absolute, out var uri)
                ? new UriImageSource
                {
                    Uri = uri,
                    CachingEnabled = true,
                    CacheValidity = TimeSpan.FromDays(14)
                }
                : "splash_logo.png";

    private (Border CardBorder, FlexLayout ActionLayout, Image IconImage) CreateThemeCard(ThemeCardModel model, bool loadIconImmediately = true)
    {
        var cornerRadius = Application.Current?.Resources.TryGetValue("CardCornerRadius", out var cr) == true &&
                           cr is CornerRadius themeRadius
            ? themeRadius
            : new CornerRadius(12);
        var borderThickness = Application.Current?.Resources.TryGetValue("CardBorderThickness", out var bt) == true &&
                              bt is double t
            ? t
            : 1.0;

        var cardBorder = new Border
        {
            HorizontalOptions = LayoutOptions.Fill,
            Padding = new Thickness(16),
            StrokeThickness = model.IsActive ? Math.Max(2.0, borderThickness) : borderThickness,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = cornerRadius
            }
        };
        cardBorder.SetDynamicResource(BackgroundColorProperty, "BgSurface");
        cardBorder.SetDynamicResource(Border.StrokeProperty, model.IsActive ? "Primary" : "BorderSubtle");

        var mainLayout = new Grid
        {
            HorizontalOptions = LayoutOptions.Fill,
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            ],
            ColumnSpacing = 14
        };

        var iconImage = new Image
        {
            WidthRequest = 56,
            HeightRequest = 56,
            VerticalOptions = LayoutOptions.Start,
            Aspect = Aspect.AspectFill,
            Clip = new RoundRectangleGeometry
            {
                CornerRadius = new CornerRadius(12),
                Rect = new Rect(0, 0, 56, 56)
            },
            Source = loadIconImmediately ? ResolveCardIconSource(model) : null
        };
        var tapPreviewIcon = new TapGestureRecognizer();
        tapPreviewIcon.Tapped += (_, _) => OpenThemePreviewModal(model);
        iconImage.GestureRecognizers.Add(tapPreviewIcon);
        mainLayout.Add(iconImage, 0);

        //используем Grid вместо VerticalStackLayout внутри Star-колонки, чтобы текст и FlexLayout переносились строго по ширине карточки на WinUI
        var contentGrid = new Grid
        {
            HorizontalOptions = LayoutOptions.Fill,
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star)],
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            ],
            RowSpacing = 5
        };

        var headerLayout = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
            JustifyContent = FlexJustify.Start,
            HorizontalOptions = LayoutOptions.Fill
        };
        var titleLabel = new Label
        {
            Text = model.Name,
            FontAttributes = FontAttributes.Bold,
            FontSize = 15,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalTextAlignment = TextAlignment.Center
        };
        titleLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontBold");
        titleLabel.SetDynamicResource(Label.TextColorProperty, "TextPrimary");
        headerLayout.Add(titleLabel);

        var versionLabel = new Label
        {
            Text = $"v{model.DisplayVersion}",
            FontSize = 11,
            VerticalOptions = LayoutOptions.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        versionLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontMedium");
        versionLabel.SetDynamicResource(Label.TextColorProperty, "TextMuted");
        headerLayout.Add(versionLabel);
        contentGrid.Add(headerLayout, 0, 0);

        contentGrid.Add(CreateAuthorBadgeView(model.Author), 0, 1);

        if (!string.IsNullOrWhiteSpace(model.Description))
        {
            var descLabel = new Label
            {
                Text = model.Description,
                FontSize = 12,
                MaxLines = 3,
                LineBreakMode = LineBreakMode.WordWrap,
                HorizontalOptions = LayoutOptions.Fill
            };
            descLabel.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
            contentGrid.Add(descLabel, 0, 2);
        }

        var badgesLayout = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
            JustifyContent = FlexJustify.Start,
            HorizontalOptions = LayoutOptions.Fill,
            Margin = new Thickness(0, 2, 0, 0)
        };
        if (model.HasVideoBackground)
        {
            badgesLayout.Add(CreateBadge(LocalizationService.Get("UiTheme_FilterVideo", "Video"), FluentIcons.Video24, Color.FromArgb("#253B82F6"), Color.FromArgb("#60A5FA")));
        }

        if (model.HasAnimatedButton)
        {
            badgesLayout.Add(CreateBadge(LocalizationService.Get("UiTheme_FilterAnim", "Animation"), FluentIcons.PlayCircle24, Color.FromArgb("#2510B981"), Color.FromArgb("#34D399")));
        }

        if (model.HasSounds)
        {
            badgesLayout.Add(CreateBadge(LocalizationService.Get("UiTheme_BadgeSounds", "Sounds"), FluentIcons.Speaker224, Color.FromArgb("#25A855F7"), Color.FromArgb("#C084FC")));
        }

        if (model.HasParticles)
        {
            badgesLayout.Add(CreateBadge(LocalizationService.Get("UiTheme_BadgeParticles", "Particles"), FluentIcons.Sparkle24, Color.FromArgb("#25EC4899"), Color.FromArgb("#F472B6")));
        }

        if (model.HasScreenOverlay || model.HasReactiveVfx)
        {
            badgesLayout.Add(CreateBadge(LocalizationService.Get("UiTheme_BadgeShaders", "Shaders"), FluentIcons.Flash24, Color.FromArgb("#25F59E0B"), Color.FromArgb("#FBBF24")));
        }

        if (model.HasFrames)
        {
            badgesLayout.Add(CreateBadge(LocalizationService.Get("UiTheme_BadgeFrame", "Frame"), FluentIcons.Image24, Color.FromArgb("#2506B6D4"), Color.FromArgb("#22D3EE")));
        }

        if (badgesLayout.Children.Count > 0)
        {
            contentGrid.Add(badgesLayout, 0, 3);
        }

        var actionLayout = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
            JustifyContent = FlexJustify.Start,
            HorizontalOptions = LayoutOptions.Fill,
            Margin = new Thickness(0, 4, 0, 0)
        };
        PopulateActionLayout(actionLayout, model);
        contentGrid.Add(actionLayout, 0, 4);
        mainLayout.Add(contentGrid, 1);
        cardBorder.Content = mainLayout;

        return (cardBorder, actionLayout, iconImage);
    }

    private void PopulateActionLayout(FlexLayout actionLayout, ThemeCardModel model)
    {
        if (model.IsActive)
        {
            var (btnActive, _) = CreateActionPill(
                LocalizationService.Get("UiTheme_ActiveBadge", "Active"),
                FluentIcons.Checkmark24,
                16,
                "Success",
                null,
                null,
                Colors.White,
                "AppFontBold",
                textResourceKey: "TextOnSuccess");
            actionLayout.Add(btnActive);

            if (model.HasUpdate && !string.IsNullOrEmpty(model.UpdateVersion))
            {
                actionLayout.Add(CreateUpdateButton(model.Id, model.Name, model.UpdateVersion, true));
            }
        }
        else if (model.IsInstalled)
        {
            var (btnApply, _) = CreateActionPill(
                LocalizationService.Get("UiTheme_ApplyShort", "Apply"),
                FluentIcons.Play24,
                15,
                "Primary",
                null,
                null,
                Colors.White,
                "AppFontBold",
                textResourceKey: "TextOnPrimary");
            AttachTapAction(btnApply, async () =>
            {
                ThemeAudioService.PlayClick();
                _ = btnApply.BounceClickAsync();
                if (_themeManager is null)
                {
                    return;
                }

                var cachedMatch = _cachedInstalledThemes.FirstOrDefault(t => string.Equals(t.Id, model.Id, StringComparison.OrdinalIgnoreCase));
                _ = cachedMatch is not null
                    ? await _themeManager.ApplyThemeAsync(cachedMatch)
                    : await _themeManager.ApplyThemeByIdAsync(model.Id);
            });
            actionLayout.Add(btnApply);

            if (model.HasUpdate && !string.IsNullOrEmpty(model.UpdateVersion))
            {
                actionLayout.Add(CreateUpdateButton(model.Id, model.Name, model.UpdateVersion, false));
            }
        }
        else
        {
            var curProg = 0.0;
            var isDownloading = _themeManager?.IsThemeDownloading(model.Id, out curProg) == true;
            var initialText = isDownloading
                ? curProg > 0
                    ? LocalizationService.Format("UiTheme_DownloadingPct", "Downloading {0}%", (int)Math.Round(curProg * 100))
                    : LocalizationService.Get("UiTheme_Downloading", "Downloading...")
                : LocalizationService.Get("UiTheme_Download", "Download");

            var (btnDownload, downloadLabel) = CreateActionPill(
                initialText,
                FluentIcons.ArrowDownload24,
                16,
                "Primary",
                null,
                null,
                Colors.White,
                "AppFontBold",
                textResourceKey: "TextOnPrimary");
            btnDownload.IsEnabled = !isDownloading;
            btnDownload.Opacity = isDownloading ? 0.7 : 1.0;
            _activeDownloadLabels[model.Id] = downloadLabel;

            AttachTapAction(btnDownload, async () =>
            {
                ThemeAudioService.PlayClick();
                await btnDownload.BounceClickAsync();
                downloadLabel.Text = LocalizationService.Get("UiTheme_Downloading", "Downloading...");
                btnDownload.IsEnabled = false;
                btnDownload.Opacity = 0.7;
                LabelStatus.IsVisible = false;

                try
                {
                    var ok = await (_themeManager?.DownloadAndInstallThemeAsync(model.Id) ?? Task.FromResult(false));
                    if (ok)
                    {
                        return;
                    }

                    downloadLabel.Text = AccountMessages.ErrorTitle;
                    btnDownload.IsEnabled = true;
                    btnDownload.Opacity = 1.0;
                    var err = _themeManager?.LastError ?? LocalizationService.Get("UiTheme_UnknownDownloadErr", "Unknown download error");
                    LabelStatus.Text = LocalizationService.Format("UiTheme_DownloadErrStatus", "Theme download error: {0}", err);
                    LabelStatus.IsVisible = true;
                    await NeoAlert.ShowAsync(LocalizationService.Get("UiTheme_DownloadErrTitle", "Theme download error"), err);
                }
                catch (Exception ex)
                {
                    downloadLabel.Text = AccountMessages.ErrorTitle;
                    btnDownload.IsEnabled = true;
                    btnDownload.Opacity = 1.0;
                    LabelStatus.Text = LocalizationService.Format("UiTheme_ExceptionFmt", "Error: {0}", ex.Message);
                    LabelStatus.IsVisible = true;
                    await NeoAlert.ShowAsync(LocalizationService.Get("UiTheme_DownloadErrTitle", "Theme download error"), ex.Message);
                }
            });
            actionLayout.Add(btnDownload);
        }

        actionLayout.Add(CreateIconSquareButton(
            FluentIcons.Eye24,
            GetAppColor("TextSecondary", Color.FromArgb("#A0A0B0")),
            LocalizationService.Get("UiTheme_PreviewTip", "Preview theme"),
            () =>
            {
                OpenThemePreviewModal(model);
                return Task.CompletedTask;
            }));

        if (model.IsInstalled)
        {
            var (btnDelete, _) = CreateActionPill(
                LocalizationService.Get("UiDlg_Delete", "Delete"),
                FluentIcons.Delete24,
                16,
                null,
                Color.FromArgb("#22EF4444"),
                Color.FromArgb("#44EF4444"),
                Color.FromArgb("#EF4444"),
                "AppFontMedium",
                12);
            ToolTipProperties.SetText(btnDelete, LocalizationService.Get("UiTheme_DeleteTip", "Delete theme"));
            AttachTapAction(btnDelete, async () =>
            {
                ThemeAudioService.PlayClick();
                await btnDelete.BounceClickAsync();
                var confirm = await NeoAlert.ShowConfirmAsync(
                    LocalizationService.Get("UiTheme_DeleteTitle", "Delete theme"),
                    LocalizationService.Format("UiTheme_DeleteConfirm", "Are you sure you want to delete theme '{0}' from your device?", model.Name),
                    LocalizationService.Get("UiDlg_Delete", "Delete"));

                if (!confirm || _themeManager is null)
                {
                    return;
                }

                if (!_themeManager.DeleteTheme(model.Id))
                {
                    await NeoAlert.ShowAsync(AccountMessages.ErrorTitle, LocalizationService.Get("UiTheme_DeleteFailed", "Failed to delete theme."));
                }

                await RefreshInstalledThemesCacheAsync();
                UpdateTabButtons();
                RenderThemes(false);
            });
            actionLayout.Add(btnDelete);
        }

        if (model.IsCommunity)
        {
            actionLayout.Add(CreateIconSquareButton(
                FluentIcons.Flag24,
                GetAppColor("TextMuted", Color.FromArgb("#A0A0B0")),
                LocalizationService.Get("UiTheme_ReportTip", "Report theme"),
                () => NeoAlert.ShowAsync(
                    LocalizationService.Get("UiTheme_ReportTitle", "Report theme"),
                    LocalizationService.Format("UiTheme_ReportSent", "Report for theme '{0}' has been sent for moderation. Thank you for helping keep the community safe!", model.Name),
                    AccountMessages.ButtonOk)));
        }
    }

    private static (Border Button, Label TextLabel) CreateActionPill(
        string text,
        FluentIcons icon,
        int iconSize,
        string? bgResourceKey,
        Color? bgColor,
        Color? strokeColor,
        Color textColor,
        string fontResourceKey,
        double paddingX = 14,
        string? textResourceKey = null)
    {
        var label = new Label
        {
            Text = text,
            FontSize = 12,
            TextColor = textColor,
            VerticalOptions = LayoutOptions.Center
        };
        label.SetDynamicResource(Label.FontFamilyProperty, fontResourceKey);
        if (textResourceKey is not null)
        {
            label.SetDynamicResource(Label.TextColorProperty, textResourceKey);
        }

        var iconView = new MauiIcon
        {
            Icon = icon,
            IconSize = iconSize,
            IconColor = textColor,
            VerticalOptions = LayoutOptions.Center
        };
        if (textResourceKey is not null)
        {
            iconView.SetDynamicResource(MauiIcon.IconColorProperty, textResourceKey);
        }

        var border = new Border
        {
            HeightRequest = 36,
            Margin = new Thickness(0, 0, 8, 6),
            Padding = new Thickness(paddingX, 0),
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(10)
            },
            StrokeThickness = strokeColor is not null ? 1 : 0,
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Spacing = 6,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    iconView,
                    label
                }
            }
        };

        if (bgResourceKey is not null)
        {
            border.SetDynamicResource(BackgroundColorProperty, bgResourceKey);
        }
        else if (bgColor is not null)
        {
            border.BackgroundColor = bgColor;
        }

        if (strokeColor is not null)
        {
            border.Stroke = strokeColor;
        }

        return (border, label);
    }

    private static Border CreateIconSquareButton(
        FluentIcons icon,
        Color iconColor,
        string tooltip,
        Func<Task> onTapAsync)
    {
        var border = new Border
        {
            HeightRequest = 36,
            WidthRequest = 36,
            Margin = new Thickness(0, 0, 8, 6),
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(10)
            },
            BackgroundColor = Color.FromArgb("#15FFFFFF"),
            Stroke = Color.FromArgb("#25FFFFFF"),
            StrokeThickness = 1,
            VerticalOptions = LayoutOptions.Center,
            Content = new MauiIcon
            {
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Icon = icon,
                IconSize = 16,
                IconColor = iconColor
            }
        };
        ToolTipProperties.SetText(border, tooltip);
        AttachTapAction(border, async () =>
        {
            ThemeAudioService.PlayClick();
            await border.BounceClickAsync();
            await onTapAsync();
        });
        return border;
    }

    private static void AttachTapAction(Border target, Func<Task> actionAsync)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            try
            {
                await actionAsync();
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[THEME STORE ACTION ERROR] {ex.Message}", ex);
            }
        };
        target.GestureRecognizers.Add(tap);
    }

    private static View CreateAuthorBadgeView(string author)
    {
        var isOfficial = string.Equals(author, "OctoCore", StringComparison.OrdinalIgnoreCase);
        if (!isOfficial)
        {
            var lbl = new Label
            {
                Text = LocalizationService.Format("UiTheme_AuthorFmt", "Author: {0}", author),
                FontSize = 12
            };
            lbl.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
            return lbl;
        }

        var layout = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
            JustifyContent = FlexJustify.Start,
            HorizontalOptions = LayoutOptions.Fill
        };

        var authorLbl = new Label
        {
            Text = LocalizationService.Format("UiTheme_AuthorFmt", "Author: {0}", author),
            FontSize = 12,
            Margin = new Thickness(0, 0, 6, 0),
            VerticalTextAlignment = TextAlignment.Center
        };
        authorLbl.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
        layout.Add(authorLbl);

        var officialLabel = new Label
        {
            Text = LocalizationService.Get("UiTheme_Official", "Official"),
            FontSize = 10,
            TextColor = Color.FromArgb("#93C5FD"),
            VerticalOptions = LayoutOptions.Center
        };
        officialLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontBold");

        var verifiedBadge = new Border
        {
            Padding = new Thickness(6, 2),
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(6)
            },
            BackgroundColor = Color.FromArgb("#253B82F6"),
            Stroke = Color.FromArgb("#603B82F6"),
            StrokeThickness = 1,
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Spacing = 4,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new MauiIcon
                    {
                        Icon = FluentIcons.CheckmarkCircle24,
                        IconSize = 13,
                        IconColor = Color.FromArgb("#60A5FA"),
                        VerticalOptions = LayoutOptions.Center
                    },
                    officialLabel
                }
            }
        };

        ToolTipProperties.SetText(verifiedBadge, LocalizationService.Get("UiTheme_OfficialTip", "Official verified theme by the OctoCore dev team"));
        layout.Add(verifiedBadge);

        return layout;
    }

    private static Border CreateBadge(string text, FluentIcons icon, Color bgColor, Color fgColor)
    {
        var badgeLabel = new Label
        {
            Text = text,
            FontSize = 10.5,
            TextColor = fgColor,
            LineBreakMode = LineBreakMode.NoWrap,
            VerticalOptions = LayoutOptions.Center
        };
        badgeLabel.SetDynamicResource(Label.FontFamilyProperty, "AppFontBold");

        return new Border
        {
            Margin = new Thickness(0, 0, 6, 6),
            Padding = new Thickness(8, 4),
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(6)
            },
            Stroke = fgColor.WithAlpha(0.28f),
            StrokeThickness = 1,
            BackgroundColor = bgColor,
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Spacing = 5,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new MauiIcon
                    {
                        Icon = icon,
                        IconSize = 13,
                        IconColor = fgColor,
                        VerticalOptions = LayoutOptions.Center
                    },
                    badgeLabel
                }
            }
        };
    }

    private Border CreateUpdateButton(string themeId, string themeName, string targetVersion, bool isActive)
    {
        var curProg = 0.0;
        var isDownloading = _themeManager?.IsThemeDownloading(themeId, out curProg) == true;
        var text = isDownloading
            ? curProg > 0
                ? LocalizationService.Format("UiTheme_UpdatingPct", "Updating {0}%", (int)Math.Round(curProg * 100))
                : LocalizationService.Get("UiTheme_Updating", "Updating...")
            : LocalizationService.Format("UiTheme_UpdateBtnFmt", "Update (v{0})", targetVersion);

        var (btnUpdate, updateLabel) = CreateActionPill(
            text,
            FluentIcons.ArrowDownload24,
            16,
            null,
            Color.FromArgb("#D97706"),
            null,
            Colors.White,
            "AppFontBold");
        btnUpdate.IsEnabled = !isDownloading;
        btnUpdate.Opacity = isDownloading ? 0.7 : 1.0;
        _activeDownloadLabels[themeId] = updateLabel;
        ToolTipProperties.SetText(btnUpdate, LocalizationService.Format("UiTheme_UpdateAvailTip", "Update available to v{0}", targetVersion));

        AttachTapAction(btnUpdate, async () =>
        {
            ThemeAudioService.PlayClick();
            await btnUpdate.BounceClickAsync();
            updateLabel.Text = LocalizationService.Get("UiTheme_Updating", "Updating...");
            btnUpdate.IsEnabled = false;
            btnUpdate.Opacity = 0.7;
            LabelStatus.IsVisible = false;

            try
            {
                var ok = await (_themeManager?.DownloadAndInstallThemeAsync(themeId) ?? Task.FromResult(false));
                if (ok)
                {
                    var msg = isActive || _themeManager?.ActiveTheme?.Id == themeId
                        ? LocalizationService.Format("UiTheme_UpdatedApplied", "Theme '{0}' updated to v{1} and applied!", themeName, targetVersion)
                        : LocalizationService.Format("UiTheme_Updated", "Theme '{0}' updated to v{1}!", themeName, targetVersion);
                    await NeoAlert.ShowAsync(LocalizationService.Get("UiTheme_UpdateTitle", "Theme update"), msg);
                }
                else
                {
                    updateLabel.Text = AccountMessages.ErrorTitle;
                    btnUpdate.IsEnabled = true;
                    btnUpdate.Opacity = 1.0;
                    var err = _themeManager?.LastError ?? LocalizationService.Get("UiTheme_UnknownUpdateErr", "Unknown update error");
                    LabelStatus.Text = LocalizationService.Format("UiTheme_UpdateErrStatus", "Theme update error: {0}", err);
                    LabelStatus.IsVisible = true;
                    await NeoAlert.ShowAsync(LocalizationService.Get("UiTheme_UpdateErrTitle", "Theme update error"), err);
                }
            }
            catch (Exception ex)
            {
                updateLabel.Text = AccountMessages.ErrorTitle;
                btnUpdate.IsEnabled = true;
                btnUpdate.Opacity = 1.0;
                LabelStatus.Text = LocalizationService.Format("UiTheme_ExceptionFmt", "Error: {0}", ex.Message);
                LabelStatus.IsVisible = true;
                await NeoAlert.ShowAsync(LocalizationService.Get("UiTheme_UpdateErrTitle", "Theme update error"), ex.Message);
            }
        });

        return btnUpdate;
    }
}
