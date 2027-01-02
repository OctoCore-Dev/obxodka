namespace obxodka.Client.Localization;

//вариант языка интерфейса с автоопределением, флагом и самоназванием
public sealed record LanguageOption(string Code, string NativeName, string Flag = "🌐")
{
    public string DisplayName => Code == LocalizationService.AutoLanguageCode
        ? LocalizationService.Get("Lang_SystemAuto", "System (Auto)")
        : NativeName;

    public string PickerDisplayName => $"{Flag} {DisplayName}";

    public override string ToString() => PickerDisplayName;
}

//единый координатор локализации клиентов (en fallback + сателлитные resx сборки по культуре ос)
public static class LocalizationService
{
    public const string AutoLanguageCode = "auto";

    private static readonly Lock s_sync = new();
    private static readonly CultureInfo s_systemUiCulture = CaptureSystemUiCulture();

    private static readonly ResourceManager s_resourceManager = new(
        "obxodka.Client.Resources.AppResources",
        typeof(LocalizationService).Assembly);

    private static readonly LanguageOption[] s_supportedLanguages =
    [
        new(AutoLanguageCode, "Auto", "🌐"),
        new("en", "English", "🇺🇸"),
        new("ru", "Русский", "🇷🇺"),
        new("pl", "Polski", "🇵🇱"),
        new("uz", "Oʻzbekcha", "🇺🇿"),
        new("be", "Беларуская", "🇧🇾"),
        new("uk", "Українська", "🇺🇦"),
        new("kk", "Қазақша", "🇰🇿"),
        new("az", "Azərbaycan", "🇦🇿"),
        new("es", "Español", "🇪🇸"),
        new("de", "Deutsch", "🇩🇪"),
        new("fr", "Français", "🇫🇷"),
        new("pt", "Português", "🇵🇹"),
        new("tr", "Türkçe", "🇹🇷"),
        new("ar", "العربية", "🇸🇦"),
        new("fa", "فارسی", "🇮🇷"),
        new("zh-Hans", "简体中文", "🇨🇳"),
        new("id", "Bahasa Indonesia", "🇮🇩"),
        new("it", "Italiano", "🇮🇹")
    ];

    private static string s_currentLanguageCode = AutoLanguageCode;
    private static CultureInfo s_currentCulture = s_systemUiCulture;

    //список всех поддерживаемых языков для ui и cli
    public static IReadOnlyList<LanguageOption> SupportedLanguages => s_supportedLanguages;

    //выбранный код языка (auto или bcp-47 код культуры)
    public static string CurrentLanguageCode
    {
        get
        {
            lock (s_sync)
            {
                return s_currentLanguageCode;
            }
        }
    }

    //активная ui-культура приложения
    public static CultureInfo CurrentCulture
    {
        get
        {
            lock (s_sync)
            {
                return s_currentCulture;
            }
        }
    }

    //событие смены активного языка интерфейса
    public static event Action? LanguageChanged;

    //инициализация языка из настроек пользователя (по умолчанию авто по системе)
    public static void Initialize()
    {
        var saved = PlatformServices.Preferences.Get(AppPreferenceKeys.AppLanguage, AutoLanguageCode);
        ApplyLanguageCore(saved, persist: false, raiseEvent: false);
    }

    //смена языка пользователем с сохранением и мгновенным обновлением ui
    public static bool SetLanguage(string? languageCode)
    {
        var normalized = NormalizeCode(languageCode);
        if (!IsSupportedOrAuto(normalized))
        {
            return false;
        }

        ApplyLanguageCore(normalized, persist: true, raiseEvent: true);
        return true;
    }

    //временное переключение культуры в текущем скоупе для детерминированных юнит-тестов
    public static IDisposable UseCultureScope(string cultureName)
    {
        string prevCode;
        CultureInfo prevCulture;
        var prevDefault = CultureInfo.DefaultThreadCurrentUICulture;
        var prevThread = CultureInfo.CurrentUICulture;

        lock (s_sync)
        {
            prevCode = s_currentLanguageCode;
            prevCulture = s_currentCulture;
            var target = ResolveCulture(cultureName);
            s_currentLanguageCode = NormalizeCode(cultureName);
            s_currentCulture = target;
            CultureInfo.DefaultThreadCurrentUICulture = target;
            CultureInfo.CurrentUICulture = target;
        }

        return new CultureScope(() =>
        {
            lock (s_sync)
            {
                s_currentLanguageCode = prevCode;
                s_currentCulture = prevCulture;
                CultureInfo.DefaultThreadCurrentUICulture = prevDefault;
                CultureInfo.CurrentUICulture = prevThread;
            }
        });
    }

    //получение локализованной строки по ключу с безопасным откатом
    public static string Get(string key, string fallback)
    {
        if (string.IsNullOrEmpty(key))
        {
            return fallback;
        }

        try
        {
            var value = s_resourceManager.GetString(key, CurrentCulture);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
        catch
        {
            return fallback;
        }
    }

    //получение и форматирование локализованной строки с подстановкой параметров
    public static string Format(string key, string fallbackFormat, params object?[] args)
    {
        var template = Get(key, fallbackFormat);
        try
        {
            return string.Format(CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return string.Format(CultureInfo.InvariantCulture, fallbackFormat, args);
        }
    }

    private static void ApplyLanguageCore(string? languageCode, bool persist, bool raiseEvent)
    {
        var normalized = NormalizeCode(languageCode);
        var nextCulture = string.Equals(normalized, AutoLanguageCode, StringComparison.OrdinalIgnoreCase)
            ? s_systemUiCulture
            : ResolveCulture(normalized);

        lock (s_sync)
        {
            s_currentLanguageCode = normalized;
            s_currentCulture = nextCulture;
            CultureInfo.DefaultThreadCurrentUICulture = string.Equals(normalized, AutoLanguageCode, StringComparison.OrdinalIgnoreCase)
                ? s_systemUiCulture
                : nextCulture;
            CultureInfo.CurrentUICulture = nextCulture;
        }

        if (persist)
        {
            PlatformServices.Preferences.Set(AppPreferenceKeys.AppLanguage, normalized);
        }

        if (raiseEvent)
        {
            LanguageChanged?.Invoke();
        }
    }

    private static bool IsSupportedOrAuto(string code) =>
        s_supportedLanguages.Any(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));

    private static string NormalizeCode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return AutoLanguageCode;
        }

        var trimmed = raw.Trim();
        if (trimmed.Equals("system", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals(AutoLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            return AutoLanguageCode;
        }

        foreach (var opt in s_supportedLanguages)
        {
            if (opt.Code.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return opt.Code;
            }
        }

        return trimmed;
    }

    private static CultureInfo CaptureSystemUiCulture()
    {
        try
        {
            var ui = CultureInfo.CurrentUICulture;
            return ui.Equals(CultureInfo.InvariantCulture) ? CultureInfo.InstalledUICulture : ui;
        }
        catch
        {
            return CultureInfo.GetCultureInfo("en");
        }
    }

    private static CultureInfo ResolveCulture(string code)
    {
        try
        {
            return CultureInfo.GetCultureInfo(code);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo("en");
        }
    }

    private sealed class CultureScope(Action onDispose) : IDisposable
    {
        private Action? _onDispose = onDispose;

        public void Dispose() => Interlocked.Exchange(ref _onDispose, null)?.Invoke();
    }
}

//реактивный узел перевода одного ключа со стабильным свойством Value для UI-привязок
public sealed class LocalizedEntry(string key) : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public string Value => LocalizationService.Get(key, key);

    //уведомляет привязанный элемент интерфейса об изменении строки перевода
    public void RaiseChanged() =>
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Value)));
}
