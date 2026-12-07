using obxodka.Shared.Themes;

namespace obxodka.Shared.Seasonal;

//фаза сезонного оформления приложения и сайта
public enum SeasonalPhase
{
    None = 0,
    Halloween = 1,
    Winter = 2,
    NewYear = 3
}

//единый профиль всех иконок, эффектов и тем для текущей сезонной фазы
public sealed record SeasonalProfile(
    SeasonalPhase Phase,
    string SeasonKey,
    string IconKey,
    string AppLogoAsset,
    string SplashLogoAsset,
    bool HasSnowOverlay,
    double SnowIntensity,
    string? OfficialThemeId,
    string? OfficialThemeTag,
    string? PreloadThemeId,
    bool ShouldOfferTheme,
    string? ThemeOfferTitle,
    string? ThemeOfferMessage,
    DateTimeOffset NextTransitionAt);

//единый хелпер сезонных событий, иконок, сплэша, снега и автосмены тем по локальному времени пользователя
public static class SeasonalEventHelper
{
    public const string OfficialNewYearThemeId = "new-year";
    public const string OfficialHalloweenThemeId = "halloween-2026";

    private static readonly TimeSpan s_maxTimerDelay = TimeSpan.FromHours(6);

    //вычисляет реальное локальное время пользователя с учетом сохраненного часового пояса при синхронизации vpn
    public static DateTimeOffset ResolveUserLocalNow(DateTimeOffset utcNow, string? originalUserTimeZoneId = null)
    {
        if (!string.IsNullOrWhiteSpace(originalUserTimeZoneId))
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(originalUserTimeZoneId);
                return TimeZoneInfo.ConvertTime(utcNow, tz);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                //если системный пояс не найден, откатываемся на локальное время ос
            }
        }

        return utcNow.ToLocalTime();
    }

    //определяет активный сезонный профиль по локальной дате пользователя (работает каждый год автоматически)
    public static SeasonalProfile Resolve(DateTimeOffset localNow)
    {
        var year = localNow.Year;
        var month = localNow.Month;
        var day = localNow.Day;
        var offset = localNow.Offset;

        //хэллоуин 15 октября - 5 ноября включительно
        if (month == 10 && day >= 15 || month == 11 && day <= 5)
        {
            var endAt = new DateTimeOffset(year, 11, 6, 0, 0, 0, offset);
            return new SeasonalProfile(
                Phase: SeasonalPhase.Halloween,
                SeasonKey: $"halloween-{year}",
                IconKey: "halloween",
                AppLogoAsset: "app_logo_halloween.png",
                SplashLogoAsset: "app_logo_halloween.png",
                HasSnowOverlay: false,
                SnowIntensity: 0.0,
                OfficialThemeId: OfficialHalloweenThemeId,
                OfficialThemeTag: "halloween",
                PreloadThemeId: null,
                ShouldOfferTheme: false,
                ThemeOfferTitle: null,
                ThemeOfferMessage: null,
                NextTransitionAt: endAt);
        }

        //новый год 1 января 00:00 - 14 января 23:59:59 включительно
        if (month == 1 && day <= 14)
        {
            var nextWinterAt = new DateTimeOffset(year, 1, 15, 0, 0, 0, offset);
            return new SeasonalProfile(
                Phase: SeasonalPhase.NewYear,
                SeasonKey: $"newyear-{year}",
                IconKey: "newyear",
                AppLogoAsset: "app_logo_newyear.png",
                SplashLogoAsset: "app_logo_newyear.png",
                HasSnowOverlay: true,
                SnowIntensity: 0.72,
                OfficialThemeId: OfficialNewYearThemeId,
                OfficialThemeTag: "newyear",
                PreloadThemeId: OfficialNewYearThemeId,
                ShouldOfferTheme: true,
                ThemeOfferTitle: "С Новым годом!",
                ThemeOfferMessage: "С Новым годом! Включить новогоднюю тему?",
                NextTransitionAt: nextWinterAt);
        }

        //зима 1 декабря - 31 декабря 23:59:59 и 15 января - конец февраля (снег всю зиму)
        if (month is 12 or 1 or 2)
        {
            var winterStartYear = month == 12 ? year : year - 1;
            var nextBoundary = month == 12
                ? new DateTimeOffset(year + 1, 1, 1, 0, 0, 0, offset)
                : new DateTimeOffset(year, 3, 1, 0, 0, 0, offset);

            var intensity = month switch
            {
                12 when day <= 14 => 0.48,
                12 when day <= 24 => 0.62,
                12 => 0.78,
                _ => 0.50
            };

            return new SeasonalProfile(
                Phase: SeasonalPhase.Winter,
                SeasonKey: $"winter-{winterStartYear}-{winterStartYear + 1}",
                IconKey: "winter",
                AppLogoAsset: "app_logo_winter.png",
                SplashLogoAsset: "app_logo_winter.png",
                HasSnowOverlay: true,
                SnowIntensity: intensity,
                OfficialThemeId: null,
                OfficialThemeTag: null,
                PreloadThemeId: month == 12 ? OfficialNewYearThemeId : null,
                ShouldOfferTheme: false,
                ThemeOfferTitle: null,
                ThemeOfferMessage: null,
                NextTransitionAt: nextBoundary);
        }

        //обычное время года (1 марта - 14 октября и 6 ноября - 30 ноября)
        var nextEventAt = month < 10 || month == 10 && day < 15
            ? new DateTimeOffset(year, 10, 15, 0, 0, 0, offset)
            : new DateTimeOffset(year, 12, 1, 0, 0, 0, offset);

        return new SeasonalProfile(
            Phase: SeasonalPhase.None,
            SeasonKey: "none",
            IconKey: "default",
            AppLogoAsset: "app_logo.png",
            SplashLogoAsset: "splash_logo.png",
            HasSnowOverlay: false,
            SnowIntensity: 0.0,
            OfficialThemeId: null,
            OfficialThemeTag: null,
            PreloadThemeId: null,
            ShouldOfferTheme: false,
            ThemeOfferTitle: null,
            ThemeOfferMessage: null,
            NextTransitionAt: nextEventAt);
    }

    //возвращает итоговый ключ иконки с учетом выбранной сезонной темы и текущей даты
    public static string ResolveEffectiveIconKey(SeasonalProfile profile, string? activeThemeId, bool seasonalEnabled = true)
    {
        if (!string.IsNullOrWhiteSpace(activeThemeId))
        {
            if (activeThemeId.Contains("new-year", StringComparison.OrdinalIgnoreCase) ||
                activeThemeId.Contains("newyear", StringComparison.OrdinalIgnoreCase) ||
                activeThemeId.Contains("new_year", StringComparison.OrdinalIgnoreCase))
            {
                return "newyear";
            }

            if (activeThemeId.Contains("halloween", StringComparison.OrdinalIgnoreCase))
            {
                return "halloween";
            }
        }

        return seasonalEnabled ? profile.IconKey : "default";
    }

    //возвращает имя ресурса логотипа внутри приложения (единая иконка для auth и sidebar)
    public static string ResolveEffectiveLogoAsset(SeasonalProfile profile, string? activeThemeId, bool seasonalEnabled = true) =>
        ResolveEffectiveIconKey(profile, activeThemeId, seasonalEnabled) switch
        {
            "winter" => "app_logo_winter.png",
            "newyear" => "app_logo_newyear.png",
            "halloween" => "app_logo_halloween.png",
            _ => "app_logo.png"
        };

    //возвращает имя ресурса логотипа для сплэш экрана
    public static string ResolveEffectiveSplashAsset(SeasonalProfile profile, string? activeThemeId, bool seasonalEnabled = true) =>
        ResolveEffectiveIconKey(profile, activeThemeId, seasonalEnabled) switch
        {
            "winter" => "app_logo_winter.png",
            "newyear" => "app_logo_newyear.png",
            "halloween" => "app_logo_halloween.png",
            _ => "splash_logo.png"
        };

    //проверяет нужен ли салют при живом переходе ровно в полночь 1 января
    public static bool IsMidnightCelebrationTransition(SeasonalPhase previous, SeasonalPhase current) =>
        previous == SeasonalPhase.Winter && current == SeasonalPhase.NewYear;

    //формирует параметры векторного снега для единого холста частиц (только для стандартной темы)
    public static ThemeVfx CreateWinterSnowVfx(double intensity) => new()
    {
        Particles = "snow",
        Intensity = Math.Clamp(intensity, 0.25, 1.0),
        Speed = 0.75,
        Size = 1.05,
        Color = "#E6F6FF",
        InteractiveParticles = true,
        TrafficReactive = true,
        ScreenOverlay = "none",
        MinSize = 4.0,
        MaxSize = 13.0,
        SwaySpeed = 1.15,
        RotationSpeed = 0.85
    };

    //вычисляет безопасную задержку до следующей сверки фазы без частого опроса
    public static TimeSpan ComputeDelayUntilNextCheck(DateTimeOffset localNow, SeasonalProfile profile)
    {
        var remaining = profile.NextTransitionAt - localNow;
        if (remaining <= TimeSpan.Zero)
        {
            return TimeSpan.FromSeconds(2);
        }

        var buffered = remaining + TimeSpan.FromMilliseconds(250);
        return buffered > s_maxTimerDelay ? s_maxTimerDelay : buffered;
    }

    //ищет подходящую официальную сезонную тему в каталоге по id или тегу
    public static ThemeCatalogItem? FindCatalogThemeForProfile(ThemeCatalogResponse? catalog, SeasonalProfile profile)
    {
        if (catalog?.Themes is not { Count: > 0 } themes)
        {
            return null;
        }

        var targetId = profile.OfficialThemeId ?? profile.PreloadThemeId;
        if (!string.IsNullOrWhiteSpace(targetId))
        {
            var exact = themes.FirstOrDefault(t => string.Equals(t.Id, targetId, StringComparison.OrdinalIgnoreCase));
            if (exact is not null)
            {
                return exact;
            }
        }

        var tag = profile.OfficialThemeTag;
        if (!string.IsNullOrWhiteSpace(tag))
        {
            return themes.FirstOrDefault(t =>
                t.Tags.Any(x => string.Equals(x, tag, StringComparison.OrdinalIgnoreCase)) &&
                t.Tags.Any(x => string.Equals(x, "official", StringComparison.OrdinalIgnoreCase)));
        }

        return null;
    }
}
