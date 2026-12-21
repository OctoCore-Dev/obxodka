namespace obxodka.Core.Models;

//менеджер синхронизации актуального списка российских доменов (v2fly category-ru) для раздельного туннелирования
public static class SplitTunnelRuleManager
{
    //единый поддерживаемый источник плоского списка российских доменов и не-.ru алиасов сервисов рф
    public const string DefaultRemoteUrl = "https://raw.githubusercontent.com/MetaCubeX/meta-rules-dat/meta/geo/geosite/category-ru.list";

    private static readonly Lock s_sync = new();
    private static HashSet<string> s_cachedDomains = [with(StringComparer.OrdinalIgnoreCase)];

    //глобальный снимок синхронизированных не-.ru доменов рф для мгновенного применения в новых политиках
    public static IReadOnlyCollection<string> CachedDomainsSnapshot
    {
        get
        {
            lock (s_sync)
            {
                return [.. s_cachedDomains];
            }
        }
    }

    //разбор строк формата ruleset (domain, +.domain, full:domain) с фильтрацией избыточных .ru/.su/.рф
    public static HashSet<string> ParseCategoryRuLines(IEnumerable<string> lines)
    {
        HashSet<string> domains = [with(StringComparer.OrdinalIgnoreCase)];

        foreach (var rawLine in lines)
        {
            var domain = ExtractRuleDomain(rawLine);
            if (!string.IsNullOrEmpty(domain) && !SplitTunnelPolicy.IsNativeRuTldDomain(domain))
            {
                _ = domains.Add(domain);
            }
        }

        return domains;
    }

    private static string? ExtractRuleDomain(string rawLine)
    {
        var line = rawLine.Trim();
        if (string.IsNullOrEmpty(line) || line.StartsWith('#') || line.StartsWith('!'))
        {
            return null;
        }

        var commentIdx = line.IndexOf('#');
        if (commentIdx >= 0)
        {
            line = line[..commentIdx].Trim();
        }

        if (line.StartsWith("+.", StringComparison.Ordinal))
        {
            line = line[2..];
        }
        else if (line.StartsWith("full:", StringComparison.OrdinalIgnoreCase))
        {
            line = line[5..];
        }
        else if (line.StartsWith("domain:", StringComparison.OrdinalIgnoreCase))
        {
            line = line[7..];
        }
        else if (line.StartsWith('.'))
        {
            line = line[1..];
        }

        var clean = line.Trim().TrimEnd('.').ToLowerInvariant();
        if (clean.Length < 3 ||
            clean.Contains('*', StringComparison.Ordinal) ||
            clean.Contains(':', StringComparison.Ordinal) ||
            clean.Any(ch => !(char.IsAsciiLetterOrDigit(ch) || ch == '.' || ch == '-' || ch == '_')))
        {
            return null;
        }

        return clean;
    }

    //загрузка синхронизированного списка доменов рф из локального кэша
    public static async Task<int> LoadFromCacheAsync(
        string cacheFilePath,
        SplitTunnelPolicy? policy = null,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(cacheFilePath))
        {
            return 0;
        }

        try
        {
            var lines = await File.ReadAllLinesAsync(cacheFilePath, cancellationToken).ConfigureAwait(false);
            var domains = ParseCategoryRuLines(lines);
            if (domains.Count > 0)
            {
                ApplyDomains(domains, policy);
                return domains.Count;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or OperationCanceledException
                                       or NotSupportedException or ArgumentException)
        {
            //игнорируем поврежденный или недоступный локальный кэш
        }

        return 0;
    }

    //загрузка и кэширование актуального списка российских доменов с удаленного источника
    public static async Task<bool> SyncFromRemoteAsync(
        string? url = null,
        string? cacheFilePath = null,
        HttpClient? httpClient = null,
        SplitTunnelPolicy? policy = null,
        CancellationToken cancellationToken = default)
    {
        var targetUrl = string.IsNullOrWhiteSpace(url) ? DefaultRemoteUrl : url;
        using var defaultClient = httpClient is null
            ? new HttpClient { Timeout = TimeSpan.FromSeconds(15) }
            : null;
        var client = httpClient ?? defaultClient!;

        try
        {
            using var response = await client.GetAsync(targetUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using (stream.ConfigureAwait(false))
            {
                using var reader = new StreamReader(stream);
                List<string> lines = [with(1024)];
                while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
                {
                    lines.Add(line);
                }

                var domains = ParseCategoryRuLines(lines);
                if (domains.Count < 10)
                {
                    return false;
                }

                ApplyDomains(domains, policy);

                if (!string.IsNullOrWhiteSpace(cacheFilePath))
                {
                    await SaveCacheAsync(cacheFilePath, domains, cancellationToken).ConfigureAwait(false);
                }
            }

            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or SocketException
                                       or InvalidOperationException or NotSupportedException or ArgumentException)
        {
            return false;
        }
    }

    private static void ApplyDomains(HashSet<string> domains, SplitTunnelPolicy? policy)
    {
        lock (s_sync)
        {
            s_cachedDomains = domains;
        }

        policy?.SetSyncedRuDomains(domains);
    }

    private static async Task SaveCacheAsync(string cacheFilePath, IEnumerable<string> domains, CancellationToken cancellationToken)
    {
        try
        {
            var dir = Path.GetDirectoryName(cacheFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                _ = Directory.CreateDirectory(dir);
            }

            var tmpPath = $"{cacheFilePath}.tmp.{Guid.NewGuid():N}";
            await File.WriteAllLinesAsync(tmpPath, domains, cancellationToken).ConfigureAwait(false);
            File.Move(tmpPath, cacheFilePath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or OperationCanceledException
                                       or NotSupportedException or ArgumentException)
        {
            // ignored
        }
    }
}
