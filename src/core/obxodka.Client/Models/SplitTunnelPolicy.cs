namespace obxodka.Core.Models;

//запись о динамическом маршруте, направленном в обход VPN-туннеля
public sealed record BypassRouteEntry(string DestinationIp, string Reason);

//политика раздельного туннелирования (Split Tunneling): подсети из ru_subnets.bin + национальные зоны + сервисы из category-ru.list
public sealed class SplitTunnelPolicy
{
    //серверы замера скорости рф (опциональный тумблер, по умолчанию через vpn)
    private static readonly FrozenSet<string> s_ruSpeedtestDomains = new[]
    {
        "speedtest.ru", "spb.speedtest.ru", "selectel.ru", "selectel.net", "rostelecom.ru", "megafon.ru", "mts.ru", "beeline.ru",
        "t2.ru", "tele2.ru", "dom.ru", "ertelecom.ru", "speedtest.customs.ru", "speedtest.yandex.ru"
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    //браузеры яндекса не блокируем в принудительный обход целиком, чтобы пользователь мог открывать зарубежные сайты под vpn
    private static readonly FrozenSet<string> s_excludedAndroidBrowsers = new[]
    {
        "com.yandex.browser", "com.yandex.browser.beta", "com.yandex.browser.alpha", "ru.yandex.browser"
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    //префиксы российских сервисов и банков android для автоматического невыключаемого обхода без жесткого списка пакетов
    private static readonly string[] s_mandatoryRuAndroidPrefixes =
    [
        "ru.yandex.", "com.yandex.", "ru.gosuslugi.", "ru.sberbank", "ru.vtb", "ru.alfabank.", "ru.raiffeisen",
        "ru.gazprombank", "ru.psbank", "ru.sovcombank", "ru.rshb", "ru.mts.bank", "com.idamob.tinkoff.", "com.tinkoff.",
        "com.vk.", "com.vkontakte.", "com.wildberries.", "ru.ozon.", "com.ozon.", "ru.nspk.", "ru.mail.", "ru.ok.",
        "ru.rutube.", "ru.kinopoisk", "ru.dublgis.", "ru.samokat.", "ru.magnit.", "ru.x5.", "ru.perekrestok.", "ru.vkusvill",
        "ru.cdek.", "ru.dns.", "ru.mvideo.", "ru.citilink.", "ru.ivi.", "ru.okko.", "ru.wink.", "ru.mos.", "ru.nalog.",
        "com.gnivc.", "com.pochta.", "ru.rzd.", "com.avito.", "com.dzen.", "ru.yoomoney.", "ru.eda.", "ru.megamarket.",
        "ru.wb.", "ru.lamoda.", "ru.apteka"
    ];

    //признаки нативных российских приложений windows в имени exe, пути установки или отображаемом названии (кириллица + латиница)
    private static readonly string[] s_mandatoryRuWindowsMarkers =
    [
        "яндекс", "yandex", "кинопоиск", "kinopoisk", "вконтакте", "vkontakte", "vkmessenger", "vkvideo", "vkmusic",
        "rutube", "рутуб", "сбер", "sber", "т-банк", "тинькофф", "tbank", "tinkoff", "госуслуги", "gosuslugi",
        "озон", "ozon", "wildberries", "вайлдберриз", "авито", "avito", "2гис", "2gis", "mail.ru", "mailru", "mirpay"
    ];

    private readonly List<BypassRouteEntry> _activeBypassRoutes = [];
    private readonly Lock _sync = new();
    private HashSet<string> _bypassedExeNames = [with(StringComparer.OrdinalIgnoreCase)];
    private HashSet<string> _bypassedExePaths = [with(StringComparer.OrdinalIgnoreCase)];
    private HashSet<string> _customDomains = [with(StringComparer.OrdinalIgnoreCase)];
    private HashSet<string> _syncedRuDomains = [with(StringComparer.OrdinalIgnoreCase), .. SplitTunnelRuleManager.CachedDomainsSnapshot];

    //политика раздельного туннелирования всегда активна для обязательного обхода рф
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool Enabled { get => true; set { } }

    //пускать ли сессии удаленного управления (RDP, AnyDesk, TeamViewer) мимо VPN во избежание обрыва связи
    public bool BypassRemoteManagement { get; set; } = true;

    //обязательный обход российских государственных, банковских, медиа и маркетплейс-ресурсов всегда включен
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool BypassRuGov { get => true; set { } }

    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool BypassRuBanks { get => true; set { } }

    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool BypassRuMedia { get => true; set { } }

    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool BypassRuMarketplaces { get => true; set { } }

    //все национальные доменные зоны и подсети ru_subnets.bin всегда идут в обход туннеля
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool BypassAllRuTlds { get => true; set { } }

    //направлять ли серверы замера скорости рф в обход туннеля (по умолчанию отключено для точного теста vpn)
    public bool BypassRuSpeedtest { get; set; }

    //количество динамически загруженных доменов из удаленного списка category-ru
    public int SyncedRuDomainsCount
    {
        get
        {
            lock (_sync)
            {
                return _syncedRuDomains.Count;
            }
        }
    }

    //пользовательские IP-адреса и подсети для прямого подключения
    public List<string> CustomBypassIps { get; private set; } = [];

    //потокобезопасное получение или перезапись списка активных динамических маршрутов
    public List<BypassRouteEntry> ActiveBypassRoutes
    {
        get => GetActiveBypassRoutes();
        set
        {
            lock (_sync)
            {
                _activeBypassRoutes.Clear();
                if (value is not null)
                {
                    _activeBypassRoutes.AddRange(value);
                }
            }
        }
    }

    //проверка наличия правил исключения исполняемых файлов
    public bool HasBypassedExecutables
    {
        get
        {
            lock (_sync)
            {
                return _bypassedExeNames.Count > 0 || _bypassedExePaths.Count > 0 || true;
            }
        }
    }

    //доменные правила всегда активны (национальные зоны рф + синхронизированные списки + пользовательские)
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Экземплярный контракт политики раздельного туннелирования")]
    public bool HasDomainRules => true;

    //защита системных процессов и адаптеров самой Обходки от случайного добавления в исключения
    public static bool IsProtectedObxodkaEntry(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        (value.Contains("obxodka", StringComparison.OrdinalIgnoreCase) ||
         value.Contains("обходка", StringComparison.OrdinalIgnoreCase) ||
         value.Contains("wintun", StringComparison.OrdinalIgnoreCase) ||
         value.Contains("octocore", StringComparison.OrdinalIgnoreCase));

    //проверка принадлежности домена к российским национальным доменным зонам
    public static bool IsNativeRuTldDomain(string normalizedDomain) =>
        normalizedDomain is "ru" or "su" or "рф" or "xn--p1ai" or "yandex" or "tatar" or "moscow" or "xn--80adxhks" ||
        normalizedDomain.EndsWith(".ru", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".su", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".рф", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".xn--p1ai", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".yandex", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".tatar", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".moscow", StringComparison.Ordinal) ||
        normalizedDomain.EndsWith(".xn--80adxhks", StringComparison.Ordinal);

    //проверка является ли пакет android обязательным российским сервисом в невыключаемом обходе
    public static bool IsMandatoryRuAndroidPackage(string? packageName)
    {
        if (string.IsNullOrWhiteSpace(packageName))
        {
            return false;
        }

        var trimmed = packageName.Trim();
        if (IsProtectedObxodkaEntry(trimmed) || s_excludedAndroidBrowsers.Contains(trimmed))
        {
            return false;
        }

        foreach (var prefix in s_mandatoryRuAndroidPrefixes)
        {
            if (trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    //проверка является ли приложение windows российским сервисом по имени exe, пути установки или заголовку
    public static bool IsMandatoryRuWindowsApp(string? exeName, string? fullPath = null, string? friendlyName = null)
    {
        if (IsProtectedObxodkaEntry(exeName) || IsProtectedObxodkaEntry(fullPath) || IsProtectedObxodkaEntry(friendlyName))
        {
            return false;
        }

        var fileName = ExtractNormalizedExeFileName(exeName);
        if (string.IsNullOrWhiteSpace(fileName) && !string.IsNullOrWhiteSpace(fullPath))
        {
            fileName = ExtractNormalizedExeFileName(fullPath);
        }

        if (fileName.Equals("browser.exe", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (fileName.Equals("vk.exe", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var marker in s_mandatoryRuWindowsMarkers)
        {
            if ((!string.IsNullOrWhiteSpace(fileName) && fileName.Contains(marker, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(fullPath) && fullPath.Contains(marker, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(friendlyName) && friendlyName.Contains(marker, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }

    private static string ExtractNormalizedExeFileName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        var fileName = Path.GetFileName(trimmed.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return string.Empty;
        }

        return fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? fileName
            : $"{fileName}.exe";
    }

    //обновление синхронизированных не-.ru доменов рф из удаленного/кэшированного списка
    public void SetSyncedRuDomains(IEnumerable<string> domains)
    {
        HashSet<string> next = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var raw in domains)
        {
            var normalized = NormalizeRuleEntry(raw);
            if (!string.IsNullOrWhiteSpace(normalized) &&
                !IsProtectedObxodkaEntry(normalized) &&
                !StunPacketInspector.IsStunHostname(normalized))
            {
                _ = next.Add(normalized);
            }
        }

        lock (_sync)
        {
            _syncedRuDomains = next;
        }
    }

    //установка списка исполняемых файлов и пакетов приложений, направляемых в обход VPN
    public void SetBypassedExecutables(IEnumerable<string> packagesOrPaths)
    {
        HashSet<string> names = [with(StringComparer.OrdinalIgnoreCase)];
        HashSet<string> paths = [with(StringComparer.OrdinalIgnoreCase)];

        foreach (var raw in packagesOrPaths)
        {
            if (string.IsNullOrWhiteSpace(raw) || IsProtectedObxodkaEntry(raw))
            {
                continue;
            }

            var trimmed = raw.Trim();
            if (trimmed.Contains('\\') || trimmed.Contains('/'))
            {
                _ = paths.Add(trimmed);
                var fileName = Path.GetFileName(trimmed.Replace('\\', '/'));
                if (!string.IsNullOrWhiteSpace(fileName) && !IsProtectedObxodkaEntry(fileName))
                {
                    AddExecutableNameVariants(names, fileName);
                }
            }
            else
            {
                AddExecutableNameVariants(names, trimmed);
            }
        }

        lock (_sync)
        {
            _bypassedExeNames = names;
            _bypassedExePaths = paths;
        }
    }

    private static void AddExecutableNameVariants(HashSet<string> names, string fileNameOrStem)
    {
        _ = names.Add(fileNameOrStem);
        _ = names.Add(fileNameOrStem.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? fileNameOrStem[..^4]
            : $"{fileNameOrStem}.exe");
    }

    //потокобезопасный снимок исключенных путей и имен исполняемых файлов
    public (string[] Paths, string[] Names) GetBypassedExecutablesSnapshot()
    {
        lock (_sync)
        {
            return ([.. _bypassedExePaths], [.. _bypassedExeNames]);
        }
    }

    //парсинг и сохранение пользовательских правил (IP-адреса, подсети, доменные имена и URL)
    public void SetCustomRules(IEnumerable<string> rawRules)
    {
        HashSet<string> domains = [with(StringComparer.OrdinalIgnoreCase)];
        List<string> ips = [];

        foreach (var raw in rawRules)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var cleaned = NormalizeRuleEntry(raw);
            if (string.IsNullOrWhiteSpace(cleaned) || IsProtectedObxodkaEntry(cleaned))
            {
                continue;
            }

            if (IPAddress.TryParse(cleaned, out var parsedIp) && parsedIp.AddressFamily == AddressFamily.InterNetwork)
            {
                if (!ips.Contains(cleaned, StringComparer.OrdinalIgnoreCase))
                {
                    ips.Add(cleaned);
                }
            }
            else
            {
                _ = domains.Add(cleaned);
            }
        }

        lock (_sync)
        {
            _customDomains = domains;
            CustomBypassIps = ips;
        }
    }

    //нормализация пользовательского правила: очистка от протоколов, слешей, портов и масок поддоменов
    public static string NormalizeRuleEntry(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var s = input.Trim().ToLowerInvariant();
        if (s.StartsWith("https://", StringComparison.Ordinal))
        {
            s = s[8..];
        }
        else if (s.StartsWith("http://", StringComparison.Ordinal))
        {
            s = s[7..];
        }

        var slashIdx = s.IndexOf('/');
        if (slashIdx >= 0)
        {
            var beforeSlash = s[..slashIdx];
            var afterSlash = s[(slashIdx + 1)..];
            if (!(IPAddress.TryParse(beforeSlash, out _) && int.TryParse(afterSlash, out var prefix) && prefix is >= 0 and <= 128))
            {
                s = beforeSlash;
            }
        }

        if (!s.Contains("::") && s.Count(c => c == ':') == 1)
        {
            var colonIdx = s.IndexOf(':');
            if (colonIdx >= 0)
            {
                s = s[..colonIdx];
            }
        }
        else if (s.StartsWith('[') && s.Contains(']'))
        {
            var closeBracket = s.IndexOf(']');
            s = s[1..closeBracket];
        }

        if (s.StartsWith("*.", StringComparison.Ordinal))
        {
            s = s[2..];
        }

        return s.Trim('.');
    }

    //проверка, должен ли процесс выполняться напрямую в обход VPN (включая обязательные приложения рф)
    public bool IsProcessBypassed(string? exeName, string? fullPath)
    {
        if (IsProtectedObxodkaEntry(exeName) || IsProtectedObxodkaEntry(fullPath))
        {
            return false;
        }

        if (IsMandatoryRuWindowsApp(exeName, fullPath))
        {
            return true;
        }

        lock (_sync)
        {
            if (_bypassedExeNames.Count == 0 && _bypassedExePaths.Count == 0)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(fullPath) && _bypassedExePaths.Contains(fullPath))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(exeName) && _bypassedExeNames.Contains(exeName))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(fullPath))
            {
                var fileName = Path.GetFileName(fullPath.Replace('\\', '/'));
                if (!string.IsNullOrWhiteSpace(fileName) && _bypassedExeNames.Contains(fileName))
                {
                    return true;
                }
            }

            return false;
        }
    }

    //проверка, должен ли сетевой домен направляться напрямую в обход VPN
    public bool IsDomainBypassed(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain) || IsProtectedObxodkaEntry(domain))
        {
            return false;
        }

        var normalized = domain.Trim().TrimEnd('.').ToLowerInvariant();
        if (normalized.Length == 0 || IsProtectedObxodkaEntry(normalized))
        {
            return false;
        }

        //stun/turn серверы никогда не пускаются в авто-обход рф чтобы исключить утечку реального ip через webrtc
        if (StunPacketInspector.IsStunHostname(normalized))
        {
            return false;
        }

        if (IsNativeRuTldDomain(normalized))
        {
            return true;
        }

        var current = normalized;
        while (!string.IsNullOrEmpty(current))
        {
            if (BypassRuSpeedtest && s_ruSpeedtestDomains.Contains(current))
            {
                return true;
            }

            lock (_sync)
            {
                if (_syncedRuDomains.Contains(current) || _customDomains.Contains(current))
                {
                    return true;
                }
            }

            var dotIdx = current.IndexOf('.');
            if (dotIdx < 0 || dotIdx + 1 >= current.Length)
            {
                break;
            }

            current = current[(dotIdx + 1)..];
        }

        return false;
    }

    //получение пользовательских доменов и правил для предварительного прогрева DNS
    public List<string> GetSeedDomainsToPreResolve()
    {
        HashSet<string> result = [with(StringComparer.OrdinalIgnoreCase)];

        if (BypassRuSpeedtest)
        {
            foreach (var d in s_ruSpeedtestDomains)
            {
                _ = result.Add(d);
            }
        }

        lock (_sync)
        {
            foreach (var d in _customDomains)
            {
                _ = result.Add(d);
            }
        }

        return [.. result];
    }

    //добавление динамического IP-маршрута в список активных исключений туннеля
    public void RecordBypassRoute(string destinationIp, string reason)
    {
        if (string.IsNullOrWhiteSpace(destinationIp))
        {
            return;
        }

        lock (_sync)
        {
            if (_activeBypassRoutes.Any(t => t.DestinationIp.Equals(destinationIp, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            _activeBypassRoutes.Add(new BypassRouteEntry(destinationIp, reason));
        }
    }

    //возвращает потокобезопасный снимок текущих активных маршрутов в обход туннеля
    public List<BypassRouteEntry> GetActiveBypassRoutes()
    {
        lock (_sync)
        {
            return [.. _activeBypassRoutes];
        }
    }

    //очистка списка активных маршрутов
    public void ClearActiveRoutes()
    {
        lock (_sync)
        {
            _activeBypassRoutes.Clear();
        }
    }
}
