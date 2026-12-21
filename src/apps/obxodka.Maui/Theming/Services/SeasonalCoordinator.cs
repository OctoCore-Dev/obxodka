namespace obxodka.Maui.Theming.Services;

//центральный координатор сезонного оформления приложения (логотипы, сплэш, снег, предзагрузка и откат тем)
public sealed class SeasonalCoordinator : IDisposable
{
    private static readonly Lazy<SeasonalCoordinator> s_current = new(() => new SeasonalCoordinator());

    private readonly Lock _stateLock = new();
    private CancellationTokenSource? _watcherCts;
    private int _isPromptingNewYear;
    private int _isPreloading;
    private bool _disposed;

    public SeasonalCoordinator()
    {
        CurrentProfile = SeasonalEventHelper.Resolve(GetUserLocalNow());
    }

    //единый экземпляр координатора для синхронного доступа из сплэша, сайдбара и окон
    public static SeasonalCoordinator Current => s_current.Value;

    //текущая сезонная фаза и ее профиль
    public SeasonalProfile CurrentProfile { get; private set; }

    //пользовательская настройка сезонных эффектов и иконок
    public bool SeasonalEffectsEnabled
    {
        get => Preferences.Default.Get(AppPreferenceKeys.SeasonalEffectsEnabled, true);
        set
        {
            var current = Preferences.Default.Get(AppPreferenceKeys.SeasonalEffectsEnabled, true);
            if (current == value)
            {
                return;
            }

            Preferences.Default.Set(AppPreferenceKeys.SeasonalEffectsEnabled, value);
            StateChanged?.Invoke(CurrentProfile, false);
        }
    }

    //событие смены фазы сезона или настроек (второй аргумент true при живом бое курантов 00:00)
    public event Action<SeasonalProfile, bool>? StateChanged;

    //возвращает реальное локальное время пользователя даже при включенной синхронизации пояса vpn
    public static DateTimeOffset GetUserLocalNow()
    {
        var originalTzId = Preferences.Default.Get(AppPreferenceKeys.OriginalUserTimeZoneId, string.Empty);
        return SeasonalEventHelper.ResolveUserLocalNow(DateTimeOffset.UtcNow, originalTzId);
    }

    //единый логотип внутри приложения (auth и sidebar)
    public string GetEffectiveLogoAsset(string? activeThemeId = null) =>
        SeasonalEventHelper.ResolveEffectiveLogoAsset(
            CurrentProfile,
            activeThemeId ?? ThemeManager.Instance?.ActiveTheme?.Id,
            SeasonalEffectsEnabled);

    //единый логотип сплэш экрана
    public string GetEffectiveSplashAsset(string? activeThemeId = null) =>
        SeasonalEventHelper.ResolveEffectiveSplashAsset(
            CurrentProfile,
            activeThemeId ?? ThemeManager.Instance?.ActiveTheme?.Id,
            SeasonalEffectsEnabled);

    //проверяет должен ли идти сезонный снег (строго только когда не активна кастомная тема)
    public bool ShouldShowSeasonalSnow(ThemeManifest? activeTheme) =>
        SeasonalEffectsEnabled && activeTheme is null && CurrentProfile.HasSnowOverlay;

    //возвращает настройки векторного снега для единого холста частиц или null
    public ThemeVfx? GetSeasonalSnowVfx(ThemeManifest? activeTheme) =>
        ShouldShowSeasonalSnow(activeTheme)
            ? SeasonalEventHelper.CreateWinterSnowVfx(CurrentProfile.SnowIntensity)
            : null;

    //запускает точный сторожевой таймер до ближайшей смены фазы (например ровно в 00:00 1 января)
    public void StartWatching()
    {
        lock (_stateLock)
        {
            if (_disposed)
            {
                return;
            }

            _watcherCts?.Cancel();
            _watcherCts?.Dispose();
            _watcherCts = new CancellationTokenSource();
            var ct = _watcherCts.Token;
            _ = WatchLoopAsync(ct);
        }
    }

    //принудительно сверяет текущую дату (вызывается при пробуждении пк или активации окна)
    public void RefreshNow()
    {
        var now = GetUserLocalNow();
        var next = SeasonalEventHelper.Resolve(now);
        SeasonalPhase prevPhase;
        bool changed;

        lock (_stateLock)
        {
            prevPhase = CurrentProfile.Phase;
            changed = prevPhase != next.Phase ||
                      !string.Equals(CurrentProfile.SeasonKey, next.SeasonKey, StringComparison.Ordinal) ||
                      Math.Abs(CurrentProfile.SnowIntensity - next.SnowIntensity) > 0.05;
            CurrentProfile = next;
        }

        if (changed)
        {
            var isMidnight = SeasonalEventHelper.IsMidnightCelebrationTransition(prevPhase, next.Phase);
            StateChanged?.Invoke(next, isMidnight);
        }
    }

    //фоновая предзагрузка официальной новогодней темы в декабре чтобы 1 января она включилась мгновенно
    public async Task PreloadSeasonalThemeIfNeededAsync(ThemeManager themeManager, CancellationToken ct = default)
    {
        if (!SeasonalEffectsEnabled)
        {
            return;
        }

        var profile = CurrentProfile;
        if (string.IsNullOrWhiteSpace(profile.PreloadThemeId))
        {
            return;
        }

        var lastTicks = Preferences.Default.Get(AppPreferenceKeys.SeasonalLastPreloadUtcTicks, 0L);
        if (lastTicks > 0 && DateTime.UtcNow - new DateTime(lastTicks, DateTimeKind.Utc) < TimeSpan.FromHours(12) &&
            themeManager.IsThemeInstalled(profile.PreloadThemeId))
        {
            return;
        }

        if (Interlocked.CompareExchange(ref _isPreloading, 1, 0) != 0)
        {
            return;
        }

        try
        {
            var catalog = await themeManager.LoadCatalogAsync(forceRefresh: true, ct).ConfigureAwait(false);
            var item = SeasonalEventHelper.FindCatalogThemeForProfile(catalog, profile);
            var targetId = item?.Id ?? profile.PreloadThemeId;
            if (string.IsNullOrWhiteSpace(targetId))
            {
                return;
            }

            var needsInstall = !themeManager.IsThemeInstalled(targetId) ||
                               (item is not null && themeManager.IsUpdateAvailable(targetId, item.Version));

            if (needsInstall)
            {
                var ok = await themeManager.DownloadAndInstallThemeAsync(targetId, ct: ct).ConfigureAwait(false);
                if (ok)
                {
                    Preferences.Default.Set(AppPreferenceKeys.SeasonalLastPreloadUtcTicks, DateTime.UtcNow.Ticks);
                    AppLogger.Log($"[Seasonal] Предзагружена сезонная тема '{targetId}'");
                }
            }
            else
            {
                Preferences.Default.Set(AppPreferenceKeys.SeasonalLastPreloadUtcTicks, DateTime.UtcNow.Ticks);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning($"[Seasonal] Не удалось предзагрузить сезонную тему: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref _isPreloading, 0);
        }
    }

    //откатывает сезонную тему назад к прошлой теме пользователя после окончания праздников (15 января)
    public async Task ApplyAutoRollbackIfSeasonEndedAsync(ThemeManager themeManager)
    {
        var appliedThemeId = Preferences.Default.Get(AppPreferenceKeys.SeasonalAppliedThemeId, string.Empty);
        var appliedSeasonKey = Preferences.Default.Get(AppPreferenceKeys.SeasonalAppliedSeasonKey, string.Empty);
        if (string.IsNullOrWhiteSpace(appliedThemeId) || string.IsNullOrWhiteSpace(appliedSeasonKey))
        {
            return;
        }

        //пока мы в том же праздничном сезоне ничего не откатываем
        if (string.Equals(appliedSeasonKey, CurrentProfile.SeasonKey, StringComparison.Ordinal))
        {
            return;
        }

        var previousThemeId = Preferences.Default.Get(AppPreferenceKeys.SeasonalPreviousThemeId, "default");
        ClearSeasonalAppliedMarkers();

        //откатываем только если у пользователя все еще стоит именно та сезонная тема
        if (!string.Equals(themeManager.ActiveTheme?.Id, appliedThemeId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(previousThemeId) ||
                string.Equals(previousThemeId, "default", StringComparison.OrdinalIgnoreCase) ||
                !await themeManager.ApplyThemeByIdAsync(previousThemeId).ConfigureAwait(false))
            {
                await themeManager.ResetToDefaultAsync().ConfigureAwait(false);
            }

            AppLogger.Log($"[Seasonal] Сезон '{appliedSeasonKey}' завершен, тема возвращена к '{previousThemeId}'");
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning($"[Seasonal] Ошибка автоотката сезонной темы: {ex.Message}");
        }
    }

    //показывает одноразовое за сезон предложение включить новогоднюю тему
    public async Task TryOfferSeasonalThemeAsync(
        ThemeManager themeManager,
        Func<string, string, string, string, Task<bool>> confirmAsync,
        CancellationToken ct = default)
    {
        if (!SeasonalEffectsEnabled)
        {
            return;
        }

        var profile = CurrentProfile;
        if (!profile.ShouldOfferTheme || string.IsNullOrWhiteSpace(profile.OfficialThemeId))
        {
            return;
        }

        var handledKey = Preferences.Default.Get(AppPreferenceKeys.SeasonalPromptHandledKey, string.Empty);
        if (string.Equals(handledKey, profile.SeasonKey, StringComparison.Ordinal))
        {
            return;
        }

        if (Interlocked.CompareExchange(ref _isPromptingNewYear, 1, 0) != 0)
        {
            return;
        }

        try
        {
            //если новогодняя тема уже включена вручную — просто фиксируем сезон
            if (string.Equals(themeManager.ActiveTheme?.Id, profile.OfficialThemeId, StringComparison.OrdinalIgnoreCase))
            {
                Preferences.Default.Set(AppPreferenceKeys.SeasonalPromptHandledKey, profile.SeasonKey);
                return;
            }

            var accepted = await confirmAsync(
                LocalizationService.Get("UiPlat_HolidayTitle", "Happy Holidays!"),
                LocalizationService.Get("UiPlat_HolidayMessage", "Happy Holidays! Enable the festive theme?"),
                LocalizationService.Get("UiPlat_EnableBtn", "Enable"),
                LocalizationService.Get("UiDlg_Later", "Later")).ConfigureAwait(false);

            Preferences.Default.Set(AppPreferenceKeys.SeasonalPromptHandledKey, profile.SeasonKey);
            if (!accepted)
            {
                return;
            }

            var previousId = themeManager.ActiveTheme?.Id ?? "default";
            var targetId = profile.OfficialThemeId;

            if (!themeManager.IsThemeInstalled(targetId))
            {
                var catalog = await themeManager.LoadCatalogAsync(forceRefresh: true, ct).ConfigureAwait(false);
                var catalogItem = SeasonalEventHelper.FindCatalogThemeForProfile(catalog, profile);
                targetId = catalogItem?.Id ?? targetId;

                if (!themeManager.IsThemeInstalled(targetId))
                {
                    var downloaded = await themeManager.DownloadAndInstallThemeAsync(targetId, ct: ct).ConfigureAwait(false);
                    if (!downloaded)
                    {
                        AppLogger.LogWarning($"[Seasonal] Не удалось скачать новогоднюю тему '{targetId}': {themeManager.LastError}");
                        return;
                    }
                }
            }

            if (await themeManager.ApplyThemeByIdAsync(targetId).ConfigureAwait(false))
            {
                Preferences.Default.Set(AppPreferenceKeys.SeasonalPreviousThemeId, previousId);
                Preferences.Default.Set(AppPreferenceKeys.SeasonalAppliedThemeId, targetId);
                Preferences.Default.Set(AppPreferenceKeys.SeasonalAppliedSeasonKey, profile.SeasonKey);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning($"[Seasonal] Ошибка предложения сезонной темы: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref _isPromptingNewYear, 0);
        }
    }

    //сброс служебных маркеров сезонной темы если пользователь сам выбрал другую тему
    public static void ClearSeasonalAppliedMarkers()
    {
        Preferences.Default.Remove(AppPreferenceKeys.SeasonalAppliedThemeId);
        Preferences.Default.Remove(AppPreferenceKeys.SeasonalAppliedSeasonKey);
        Preferences.Default.Remove(AppPreferenceKeys.SeasonalPreviousThemeId);
    }

    private async Task WatchLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var now = GetUserLocalNow();
                var profile = CurrentProfile;
                var delay = SeasonalEventHelper.ComputeDelayUntilNextCheck(now, profile);
                await Task.Delay(delay, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested)
                {
                    break;
                }

                RefreshNow();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning($"[Seasonal] Ошибка цикла наблюдения за датой: {ex.Message}");
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    public void Dispose()
    {
        lock (_stateLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _watcherCts?.Cancel();
            _watcherCts?.Dispose();
            _watcherCts = null;
        }
    }
}
