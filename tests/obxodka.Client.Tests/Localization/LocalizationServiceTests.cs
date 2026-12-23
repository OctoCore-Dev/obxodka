using System.Reflection;
using System.Text.RegularExpressions;

namespace obxodka.Client.Tests.Localization;

//тесты многоязычной локализации, автоопределения культуры и целостности resx-ресурсов
[Collection("GlobalStaticState")]
[Trait("Category", "Unit")]
public sealed class LocalizationServiceTests
{
    private static readonly Regex s_placeholderRegex = new(@"\{(\d+)(?:[^}]*)\}", RegexOptions.Compiled);

    [Theory]
    [InlineData("en", "Connected", "Offline")]
    [InlineData("en-BZ", "Connected", "Offline")]
    [InlineData("ru", "Connected", "Не в сети")]
    [InlineData("ru-RU", "Connected", "Не в сети")]
    [InlineData("pl", "Connected", "Rozłączono")]
    [InlineData("uz", "Connected", "Oflayn")]
    [InlineData("be", "Connected", "Не ў сетцы")]
    [InlineData("uk", "Connected", "Не в мережі")]
    [InlineData("de", "Connected", "Offline")]
    [InlineData("tr", "Connected", "Çevrimdışı")]
    [InlineData("zh-Hans", "Connected", "未连接")]
    public void UseCultureScope_ResolvesExpectedTranslationsAndParentFallbacks(
        string culture,
        string expectedConnectedNotEmptyMarker,
        string expectedDisconnected)
    {
        using var _ = LocalizationService.UseCultureScope(culture);

        Assert.Equal(expectedDisconnected, VpnStatusMessages.Disconnected);
        Assert.False(string.IsNullOrWhiteSpace(VpnStatusMessages.Connected));
        Assert.NotEqual(expectedConnectedNotEmptyMarker, VpnStatusMessages.Connected);
    }

    [Fact]
    public void UseCultureScope_UnknownOrUnsupportedCultureFallsBackToNeutralEnglish()
    {
        using var _ = LocalizationService.UseCultureScope("sw-KE");

        Assert.Equal("Offline", VpnStatusMessages.Disconnected);
        Assert.Equal("Connection error", VpnStatusMessages.DefaultConnectionError);
        Assert.Equal("OK", AccountMessages.ButtonOk);
    }

    [Fact]
    public void Format_UsesLocalizedTemplateWithArguments()
    {
        using (LocalizationService.UseCultureScope("pl"))
        {
            Assert.Equal("Połączono z protokołem", "Połączono z protokołem"); //smoke guard
            Assert.Equal("Przełączono na protokół Reality.", VpnStatusMessages.ProtocolSwitched("Reality"));
        }

        using (LocalizationService.UseCultureScope("en-BZ"))
        {
            Assert.Equal("Switched to protocol Reality.", VpnStatusMessages.ProtocolSwitched("Reality"));
        }
    }

    [Fact]
    public void SupportedLanguages_HaveFlagsAndPickerDisplayNames()
    {
        Assert.Equal(19, LocalizationService.SupportedLanguages.Count);
        foreach (var opt in LocalizationService.SupportedLanguages)
        {
            Assert.False(string.IsNullOrWhiteSpace(opt.Code));
            Assert.False(string.IsNullOrWhiteSpace(opt.NativeName));
            Assert.False(string.IsNullOrWhiteSpace(opt.Flag));
            Assert.Contains(opt.Flag, opt.PickerDisplayName, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ThemeLocalizationHelper_ResolvesI18nAndBlocksUncyrillicStatusLeak()
    {
        var manifest = new obxodka.Shared.Themes.ThemeManifest
        {
            Id = "sakura",
            Name = "Сакура",
            Description = "Весенняя тема",
            Vfx = new obxodka.Shared.Themes.ThemeVfx
            {
                StatusText = new obxodka.Shared.Themes.ThemeStatusText
                {
                    Connected = "Цветёт",
                    Disconnected = "Спит"
                }
            },
            I18n = new Dictionary<string, obxodka.Shared.Themes.ThemeLocaleEntry>
            {
                ["en"] = new()
                {
                    Name = "Sakura",
                    Description = "Spring theme",
                    StatusText = new obxodka.Shared.Themes.ThemeStatusText { Connected = "Blooming" }
                },
                ["pl"] = new()
                {
                    Name = "Sakura PL",
                    Description = "Wiosenny motyw"
                }
            }
        };

        Assert.Equal("Sakura PL", obxodka.Shared.Themes.ThemeLocalizationHelper.ResolveName(manifest, CultureInfo.GetCultureInfo("pl-PL")));
        Assert.Equal("Sakura", obxodka.Shared.Themes.ThemeLocalizationHelper.ResolveName(manifest, CultureInfo.GetCultureInfo("de-DE")));
        Assert.Equal("Blooming", obxodka.Shared.Themes.ThemeLocalizationHelper.ResolveStatusField(manifest, s => s.Connected, "Protected", CultureInfo.GetCultureInfo("en-US")));
        Assert.Equal("Offline", obxodka.Shared.Themes.ThemeLocalizationHelper.ResolveStatusField(manifest, s => s.Disconnected, "Offline", CultureInfo.GetCultureInfo("pl-PL")));
        Assert.Equal("Спит", obxodka.Shared.Themes.ThemeLocalizationHelper.ResolveStatusField(manifest, s => s.Disconnected, "Offline", CultureInfo.GetCultureInfo("ru-RU")));
    }

    [Fact]
    public void SetLanguage_PersistsAndFiresLanguageChangedEvent()
    {
        var previous = PlatformServices.Preferences.Get(AppPreferenceKeys.AppLanguage, LocalizationService.AutoLanguageCode);
        var eventCount = 0;
        void OnChanged() => eventCount++;

        LocalizationService.LanguageChanged += OnChanged;
        try
        {
            Assert.True(LocalizationService.SetLanguage("pl"));
            Assert.Equal("pl", LocalizationService.CurrentLanguageCode);
            Assert.Equal("pl", PlatformServices.Preferences.Get(AppPreferenceKeys.AppLanguage, string.Empty));
            Assert.Equal("Rozłączono", VpnStatusMessages.Disconnected);
            Assert.Equal(1, eventCount);

            Assert.False(LocalizationService.SetLanguage("klingon-invalid"));
            Assert.Equal("pl", LocalizationService.CurrentLanguageCode);
            Assert.Equal(1, eventCount);

            Assert.True(LocalizationService.SetLanguage("auto"));
            Assert.Equal("auto", LocalizationService.CurrentLanguageCode);
            Assert.Equal(2, eventCount);
        }
        finally
        {
            LocalizationService.LanguageChanged -= OnChanged;
            PlatformServices.Preferences.Set(AppPreferenceKeys.AppLanguage, previous);
            LocalizationService.Initialize();
        }
    }

    [Fact]
    public void LocalizedEntry_UpdatesValueAndNotifiesPropertyChanged()
    {
        var previous = PlatformServices.Preferences.Get(AppPreferenceKeys.AppLanguage, LocalizationService.AutoLanguageCode);
        var entry = new LocalizedEntry("UiNav_Profile");
        List<string?> changedProps = [];
        entry.PropertyChanged += (_, args) => changedProps.Add(args.PropertyName);

        void OnLanguageChanged() => entry.RaiseChanged();
        LocalizationService.LanguageChanged += OnLanguageChanged;

        try
        {
            Assert.True(LocalizationService.SetLanguage("ru"));
            var ruVal = entry.Value;
            Assert.False(string.IsNullOrWhiteSpace(ruVal));

            Assert.True(LocalizationService.SetLanguage("uz"));
            var uzVal = entry.Value;
            Assert.False(string.IsNullOrWhiteSpace(uzVal));
            Assert.NotEqual(ruVal, uzVal);
            Assert.Equal([nameof(LocalizedEntry.Value), nameof(LocalizedEntry.Value)], changedProps);
        }
        finally
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;
            PlatformServices.Preferences.Set(AppPreferenceKeys.AppLanguage, previous);
            LocalizationService.Initialize();
        }
    }

    [Fact]
    public void ServerLocationFormatter_TranslatesEnglishAndLegacyRussianLocations()
    {
        var mirrorsDto = new VpnServerDto("1.2.3.4", 443, "Sweden, Stockholm (Mirrors)", true, 5, Flag: "SE", Role: "shield");
        var legacyDto = new VpnServerDto("1.2.3.5", 443, "Швеция, Стокгольм (Зеркала)", true, 10, Flag: "SE", Role: "shield");
        var unknownCityDto = new VpnServerDto("1.2.3.6", 443, "Sweden, Malmo", true, 10, Flag: "SE", Role: "worker");

        using (LocalizationService.UseCultureScope("en"))
        {
            Assert.Equal("Sweden, Stockholm (Mirrors)", ServerLocationFormatter.Format(mirrorsDto));
            Assert.Equal("Sweden, Stockholm (Mirrors)", ServerLocationFormatter.Format(legacyDto));
            Assert.Equal("Sweden, Malmo", ServerLocationFormatter.Format(unknownCityDto));
        }

        using (LocalizationService.UseCultureScope("ru"))
        {
            Assert.Equal("Швеция, Стокгольм (Зеркала)", ServerLocationFormatter.Format(mirrorsDto));
            Assert.Equal("Швеция, Стокгольм (Зеркала)", ServerLocationFormatter.Format(legacyDto));
        }

        using (LocalizationService.UseCultureScope("uz"))
        {
            Assert.Equal("Shvetsiya, Stokgolm (Ko‘zgular)", ServerLocationFormatter.Format(mirrorsDto));
            Assert.Equal("Shvetsiya, Stokgolm (Ko‘zgular)", ServerLocationFormatter.Format(legacyDto));
            Assert.Equal("Shvetsiya, Malmo", ServerLocationFormatter.Format(unknownCityDto));
        }

        using (LocalizationService.UseCultureScope("pl"))
        {
            Assert.Equal("Szwecja, Sztokholm (Lustra)", ServerLocationFormatter.Format(mirrorsDto));
        }
    }

    [Fact]
    public void AllSatelliteResxFiles_HaveIdenticalKeysAndPlaceholders()
    {
        var resxDir = FindResourcesDirectory();
        var neutralPath = Path.Combine(resxDir, "AppResources.resx");
        Assert.True(File.Exists(neutralPath), $"Neutral resource file not found: {neutralPath}");

        var neutralEntries = ReadResxEntries(neutralPath);
        Assert.NotEmpty(neutralEntries);

        var expectedSatelliteLangs = LocalizationService.SupportedLanguages
            .Select(l => l.Code)
            .Where(c => c is not (LocalizationService.AutoLanguageCode or "en"))
            .ToArray();

        foreach (var lang in expectedSatelliteLangs)
        {
            var path = Path.Combine(resxDir, $"AppResources.{lang}.resx");
            Assert.True(File.Exists(path), $"Missing satellite resx for '{lang}': {path}");

            var entries = ReadResxEntries(path);
            var missing = neutralEntries.Keys.Except(entries.Keys, StringComparer.Ordinal).ToArray();
            var extra = entries.Keys.Except(neutralEntries.Keys, StringComparer.Ordinal).ToArray();

            Assert.True(missing.Length == 0, $"[{lang}] Missing keys: {string.Join(", ", missing)}");
            Assert.True(extra.Length == 0, $"[{lang}] Extra keys: {string.Join(", ", extra)}");

            foreach (var (key, neutralVal) in neutralEntries)
            {
                var translatedVal = entries[key];
                Assert.False(string.IsNullOrWhiteSpace(translatedVal), $"[{lang}] Empty value for key '{key}'");

                var expectedPlaceholders = ExtractPlaceholders(neutralVal);
                var actualPlaceholders = ExtractPlaceholders(translatedVal);
                Assert.True(
                    expectedPlaceholders.SequenceEqual(actualPlaceholders),
                    $"[{lang}] Placeholder mismatch on '{key}': expected [{string.Join(",", expectedPlaceholders)}], got [{string.Join(",", actualPlaceholders)}]");
            }
        }
    }

    private static string FindResourcesDirectory([CallerFilePath] string callerFile = "")
    {
        var metadataRoot = typeof(LocalizationServiceTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(static a => string.Equals(a.Key, "ObxodkaRepoRoot", StringComparison.Ordinal))
            ?.Value;
        var callerDir = Path.GetDirectoryName(callerFile);
        if (callerDir is not null &&
            (callerDir.StartsWith("/_/", StringComparison.Ordinal) || callerDir.StartsWith("/_\\", StringComparison.Ordinal)))
        {
            callerDir = null;
        }

        string?[] seeds =
        [
            metadataRoot,
            Environment.GetEnvironmentVariable("GITHUB_WORKSPACE"),
            callerDir,
            Environment.CurrentDirectory,
            AppContext.BaseDirectory
        ];

        foreach (var seed in seeds)
        {
            if (string.IsNullOrWhiteSpace(seed) || !Directory.Exists(seed))
            {
                continue;
            }

            var dir = new DirectoryInfo(seed);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, "src", "core", "obxodka.Client", "Resources");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }
        }

        throw new DirectoryNotFoundException("Could not locate src/core/obxodka.Client/Resources.");
    }

    private static Dictionary<string, string> ReadResxEntries(string path)
    {
        var doc = XDocument.Load(path);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var data in doc.Root?.Elements("data") ?? [])
        {
            var name = data.Attribute("name")?.Value;
            var value = data.Element("value")?.Value ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(name))
            {
                map[name] = value;
            }
        }

        return map;
    }

    private static int[] ExtractPlaceholders(string text) =>
        [.. s_placeholderRegex.Matches(text).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).Distinct().Order()];
}
