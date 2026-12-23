namespace obxodka.Pages.Store;

public sealed partial class ThemeStoreView
{
    //флаг открытого состояния превью темы
    public bool IsPreviewModalOpen => ThemePreviewModalOverlay?.IsVisible == true;

    private void OpenThemePreviewModal(ThemeCardModel model)
    {
        _previewModalModel = model;
        PreviewModalTitleLabel.Text = model.Name;
        PreviewModalVersionLabel.Text = $"v{model.DisplayVersion}";
        PreviewModalAuthorLabel.Text = LocalizationService.Format("UiTheme_AuthorFmt", "Author: {0}", model.Author);
        PreviewModalDescLabel.Text = !string.IsNullOrWhiteSpace(model.Description)
            ? model.Description
            : LocalizationService.Get("UiTheme_CustomDescFallback", "Custom Obxodka theme.");

        PreviewModalBannerImage.Source = ResolvePreviewBannerSource(model);

        PreviewModalSwatchesLayout.Children.Clear();
        if (model.Colors is { } colors)
        {
            string?[] hexes = [colors.Primary, colors.Accent, colors.BgBase, colors.BgSurface, colors.Success];
            foreach (var swatchColor in hexes
                         .OfType<string>()
                         .Where(static hex => !string.IsNullOrWhiteSpace(hex))
                         .Select(static hex => Color.TryParse(hex, out var parsed) ? parsed : null)
                         .OfType<Color>())
            {
                PreviewModalSwatchesLayout.Children.Add(new Border
                {
                    WidthRequest = 24,
                    HeightRequest = 24,
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(12)
                    },
                    BackgroundColor = swatchColor,
                    Stroke = GetAppColor("BorderMedium", Colors.Gray),
                    StrokeThickness = 1
                });
            }
        }

        PreviewModalSwatchesLayout.IsVisible = PreviewModalSwatchesLayout.Children.Count > 0;

        PreviewModalBadgesLayout.Children.Clear();
        if (model.HasVideoBackground)
        {
            PreviewModalBadgesLayout.Children.Add(CreateBadge(LocalizationService.Get("UiTheme_PreviewVideoBg", "Video background"), FluentIcons.Video24, Color.FromArgb("#253B82F6"),
                Color.FromArgb("#60A5FA")));
        }

        if (model.HasAnimatedButton)
        {
            PreviewModalBadgesLayout.Children.Add(CreateBadge(LocalizationService.Get("UiTheme_PreviewAnimBtn", "Animated button"), FluentIcons.PlayCircle24, Color.FromArgb("#2510B981"),
                Color.FromArgb("#34D399")));
        }

        if (model.HasSounds)
        {
            PreviewModalBadgesLayout.Children.Add(CreateBadge(LocalizationService.Get("UiTheme_PreviewSoundPack", "Sound pack"), FluentIcons.Speaker224, Color.FromArgb("#25A855F7"),
                Color.FromArgb("#C084FC")));
        }

        if (model.HasParticles)
        {
            PreviewModalBadgesLayout.Children.Add(CreateBadge(LocalizationService.Get("UiTheme_BadgeParticles", "Particles"), FluentIcons.Sparkle24, Color.FromArgb("#25EC4899"),
                Color.FromArgb("#F472B6")));
        }

        if (model.HasScreenOverlay || model.HasReactiveVfx)
        {
            PreviewModalBadgesLayout.Children.Add(CreateBadge(LocalizationService.Get("UiTheme_PreviewShaders", "Screen shaders"), FluentIcons.Flash24, Color.FromArgb("#25F59E0B"),
                Color.FromArgb("#FBBF24")));
        }

        LabelPreviewModalAction.Text = model.IsActive
            ? LocalizationService.Get("UiTheme_AlreadyActive", "Theme is already active")
            : model.IsInstalled
                ? LocalizationService.Get("UiTheme_ApplyTheme", "Apply theme")
                : LocalizationService.Get("UiTheme_DownloadAndApply", "Download and apply");
        BtnPreviewModalAction.Opacity = model.IsActive ? 0.6 : 1.0;

        _ = MainPage.Current?.SetSidebarDimmedAsync(true);
        ThemePreviewModalOverlay.IsVisible = true;
        ThemePreviewModalOverlay.InputTransparent = false;
        ThemePreviewModalCard.Scale = 0.92;
        ThemePreviewModalCard.Opacity = 0;

        _ = ThemePreviewModalOverlay.FadeToAsync(1.0, 180, Easing.CubicOut);
        _ = ThemePreviewModalCard.FadeToAsync(1.0, 180, Easing.CubicOut);
        _ = ThemePreviewModalCard.ScaleToAsync(1.0, 220, Easing.SpringOut);
    }

    private void OnClosePreviewModalClicked(object? sender, EventArgs e)
    {
        ThemeAudioService.PlayClick();
        _ = ClosePreviewModalAsync();
    }

    private static ImageSource ResolvePreviewBannerSource(ThemeCardModel model) =>
        TryLoadLocalImage(model.LocalPreviewPath)
        ?? TryCreateRemoteImage(model.RemotePreviewUrl)
        ?? TryLoadLocalImage(model.LocalIconPath)
        ?? TryCreateRemoteImage(model.RemoteIconUrl)
        ?? ImageSource.FromFile("splash_logo.png");

    private static ImageSource? TryLoadLocalImage(string? path) =>
        !string.IsNullOrEmpty(path) && File.Exists(path) ? LoadLocalImage(path) : null;

    private static UriImageSource? TryCreateRemoteImage(string? url) =>
        !string.IsNullOrEmpty(url) && Uri.TryCreate(ThemeManager.ToMirrorUrl(url), UriKind.Absolute, out var uri)
            ? CreateCachedUriImageSource(uri)
            : null;

    private static UriImageSource CreateCachedUriImageSource(Uri uri) =>
        new()
        {
            Uri = uri,
            CachingEnabled = true,
            CacheValidity = TimeSpan.FromDays(14)
        };

    public async Task ClosePreviewModalAsync()
    {
        ThemePreviewModalOverlay.InputTransparent = true;
        _ = MainPage.Current?.SetSidebarDimmedAsync(false);
        _ = ThemePreviewModalCard.ScaleToAsync(0.92, 150, Easing.CubicIn);
        _ = ThemePreviewModalCard.FadeToAsync(0, 150, Easing.CubicIn);
        _ = await ThemePreviewModalOverlay.FadeToAsync(0, 150, Easing.CubicIn);
        ThemePreviewModalOverlay.IsVisible = false;
    }

    private async void OnPreviewModalActionClickedAsync(object? sender, EventArgs e)
    {
        try
        {
            if (_previewModalModel is not { } model || _themeManager is null)
            {
                return;
            }

            ThemeAudioService.PlayClick();
            if (model.IsActive)
            {
                await ClosePreviewModalAsync();
                return;
            }

            if (model.IsInstalled)
            {
                _ = await _themeManager.ApplyThemeByIdAsync(model.Id);
                await ClosePreviewModalAsync();
                return;
            }

            LabelPreviewModalAction.Text = LocalizationService.Get("UiTheme_Downloading", "Downloading...");
            var ok = await _themeManager.DownloadAndInstallThemeAsync(model.Id);
            if (ok)
            {
                _ = await _themeManager.ApplyThemeByIdAsync(model.Id);
                await ClosePreviewModalAsync();
            }
            else
            {
                LabelPreviewModalAction.Text = LocalizationService.Get("UiTheme_DownloadErrorStatus", "Download error");
                var err = _themeManager.LastError ?? LocalizationService.Get("UiTheme_DownloadFailedFallback", "Failed to download theme.");
                await NeoAlert.ShowAsync(LocalizationService.Get("UiTheme_DownloadErrTitle", "Theme download error"), err);
            }
        }
        catch
        {
            //игнор
        }
    }
}
