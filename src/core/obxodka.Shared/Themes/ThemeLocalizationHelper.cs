namespace obxodka.Shared.Themes;

//разрешение локализованных текстов темы с безопасным откатом к текущему языку интерфейса
public static class ThemeLocalizationHelper
{
    //выбор переведенного названия темы из словаря i18n
    public static string ResolveName(ThemeManifest manifest, CultureInfo? culture = null) =>
        ResolveField(manifest.I18n, e => e.Name, manifest.Name, culture) ?? manifest.Name;

    //выбор переведенного описания темы из словаря i18n
    public static string? ResolveDescription(ThemeManifest manifest, CultureInfo? culture = null) =>
        ResolveField(manifest.I18n, e => e.Description, manifest.Description, culture);

    //выбор переведенного названия темы в каталоге
    public static string ResolveName(ThemeCatalogItem item, CultureInfo? culture = null) =>
        ResolveField(item.I18n, e => e.Name, item.Name, culture) ?? item.Name;

    //выбор переведенного описания темы в каталоге
    public static string ResolveDescription(ThemeCatalogItem item, CultureInfo? culture = null) =>
        ResolveField(item.I18n, e => e.Description, item.Description, culture) ?? item.Description;

    //выбор статусной надписи темы с защитой от показа непереведенной кириллицы в других языках
    public static string ResolveStatusField(
        ThemeManifest? manifest,
        Func<ThemeStatusText, string?> selector,
        string fallback,
        CultureInfo? culture = null)
    {
        if (manifest is null)
        {
            return fallback;
        }

        var localized = ResolveField(
            manifest.I18n,
            e => e.StatusText is { } st ? selector(st) : null,
            null,
            culture);
        if (!string.IsNullOrWhiteSpace(localized))
        {
            return localized;
        }

        var authorText = manifest.Vfx?.StatusText is { } rawSt ? selector(rawSt) : null;
        if (string.IsNullOrWhiteSpace(authorText))
        {
            return fallback;
        }

        var uiCulture = culture ?? CultureInfo.CurrentUICulture;
        if (ContainsCyrillic(authorText) && !IsCyrillicCulture(uiCulture))
        {
            return fallback;
        }

        return authorText;
    }

    private static string? ResolveField(
        Dictionary<string, ThemeLocaleEntry>? i18n,
        Func<ThemeLocaleEntry, string?> selector,
        string? authorFallback,
        CultureInfo? culture)
    {
        if (i18n is null || i18n.Count == 0)
        {
            return authorFallback;
        }

        var current = culture ?? CultureInfo.CurrentUICulture;
        if (TryGetEntry(i18n, current.Name, out var exactEntry))
        {
            var val = selector(exactEntry);
            if (!string.IsNullOrWhiteSpace(val))
            {
                return val;
            }
        }

        if (TryGetEntry(i18n, current.TwoLetterISOLanguageName, out var parentEntry))
        {
            var val = selector(parentEntry);
            if (!string.IsNullOrWhiteSpace(val))
            {
                return val;
            }
        }

        if (!string.Equals(current.TwoLetterISOLanguageName, "en", StringComparison.OrdinalIgnoreCase) &&
            TryGetEntry(i18n, "en", out var enEntry))
        {
            var val = selector(enEntry);
            if (!string.IsNullOrWhiteSpace(val))
            {
                return val;
            }
        }

        return authorFallback;
    }

    private static bool TryGetEntry(
        Dictionary<string, ThemeLocaleEntry> i18n,
        string key,
        out ThemeLocaleEntry entry)
    {
        if (i18n.TryGetValue(key, out var direct))
        {
            entry = direct;
            return true;
        }

        foreach (var kv in i18n)
        {
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                entry = kv.Value;
                return true;
            }
        }

        entry = default!;
        return false;
    }

    private static bool IsCyrillicCulture(CultureInfo culture)
    {
        var iso = culture.TwoLetterISOLanguageName;
        return iso.Equals("ru", StringComparison.OrdinalIgnoreCase) ||
               iso.Equals("be", StringComparison.OrdinalIgnoreCase) ||
               iso.Equals("uk", StringComparison.OrdinalIgnoreCase) ||
               iso.Equals("kk", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsCyrillic(string text)
    {
        foreach (var ch in text)
        {
            if (ch is >= '\u0400' and <= '\u04FF')
            {
                return true;
            }
        }

        return false;
    }
}
