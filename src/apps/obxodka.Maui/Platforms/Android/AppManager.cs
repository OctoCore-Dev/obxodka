using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Application = Android.App.Application;
using Path = System.IO.Path;

namespace obxodka;

//управление списком установленных приложений и исключениями из vpn туннеля (split tunneling)
[SupportedOSPlatform("android30.0")]
public sealed class AppManager : IAppManager
{
    private const string BypassedAppsKey = "obxodka_bypassed_apps";

    private const string SplitInitializedKey = "obxodka_split_initialized";
    private const long MandatoryCacheTtlMs = 30_000;
    private static readonly Lock s_cacheLock = new();
    private static List<AppInfoItem>? s_cachedApps;
    private static List<string>? s_cachedMandatoryPackages;
    private static long s_mandatoryCacheTicks;

    private static string PersistentFilePath => Path.Join(FileSystem.AppDataDirectory, "split_tunnel_apps.json");

    //получение списка установленных приложений с иконками и статусом исключения
    public Task<List<AppInfoItem>> GetInstalledAppsAsync() =>
        Task.Run(() =>
        {
            var apps = new List<AppInfoItem>();
            var context = Application.Context;
            var pm = context.PackageManager;
            if (pm is null)
            {
                return apps;
            }

            bool hasCachedApps;
            lock (s_cacheLock)
            {
                hasCachedApps = s_cachedApps is { Count: > 0 };
            }

            var bypassed = GetBypassedPackagesCore(forceRefreshMandatory: !hasCachedApps).ToHashSet(StringComparer.OrdinalIgnoreCase);

            lock (s_cacheLock)
            {
                if (s_cachedApps is { Count: > 0 })
                {
                    foreach (var app in s_cachedApps)
                    {
                        var isLocked = SplitTunnelPolicy.IsMandatoryRuAndroidPackage(app.PackageName);
                        app.IsLocked = isLocked;
                        app.IsBypassed = isLocked || bypassed.Contains(app.PackageName);
                    }

                    return [.. s_cachedApps];
                }
            }

            var cacheDir = FileSystem.Current.CacheDirectory;
            var iconsDir = Path.Join(cacheDir, "AppIcons");
            _ = Directory.CreateDirectory(iconsDir);

            var mainIntent = new Intent(Intent.ActionMain, null);
            _ = mainIntent.AddCategory(Intent.CategoryLauncher);

            var resolveInfos = pm.QueryIntentActivities(mainIntent, 0);
            HashSet<string> seenPackages = [with(StringComparer.OrdinalIgnoreCase)];
            var pendingIcons = new List<(ApplicationInfo appInfo, string pkgName, string iconPath)>();

            foreach (var ri in resolveInfos)
            {
                if (ri.ActivityInfo?.ApplicationInfo is not { } appInfo)
                {
                    continue;
                }

                var pkgName = appInfo.PackageName ?? string.Empty;
                if (string.IsNullOrEmpty(pkgName) ||
                    pkgName.Equals(context.PackageName, StringComparison.OrdinalIgnoreCase) ||
                    pkgName.Contains("obxodka", StringComparison.OrdinalIgnoreCase) ||
                    !seenPackages.Add(pkgName))
                {
                    continue;
                }

                var appName = ri.LoadLabel(pm);
                if (appName.Contains("obxodka", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var iconPath = Path.Join(iconsDir, $"{pkgName}.png");
                var hasIcon = File.Exists(iconPath);

                if (!hasIcon)
                {
                    pendingIcons.Add((appInfo, pkgName, iconPath));
                }

                var isLocked = SplitTunnelPolicy.IsMandatoryRuAndroidPackage(pkgName);
                apps.Add(new AppInfoItem
                {
                    Name = appName,
                    PackageName = pkgName,
                    IsLocked = isLocked,
                    IsBypassed = isLocked || bypassed.Contains(pkgName),
                    IconPath = hasIcon ? iconPath : null
                });
            }

            foreach (var bypassedPkg in bypassed.Where(bypassedPkg => !bypassedPkg.Contains("obxodka", StringComparison.OrdinalIgnoreCase))
                         .Where(seenPackages.Add))
            {
                try
                {
                    var appInfo = pm.GetApplicationInfo(bypassedPkg, 0);
                    var appName = appInfo.LoadLabel(pm);
                    if (appName.Contains("obxodka", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var iconPath = Path.Join(iconsDir, $"{bypassedPkg}.png");
                    var hasIcon = File.Exists(iconPath);

                    if (!hasIcon)
                    {
                        pendingIcons.Add((appInfo, bypassedPkg, iconPath));
                    }

                    var isLocked = SplitTunnelPolicy.IsMandatoryRuAndroidPackage(bypassedPkg);
                    apps.Add(new AppInfoItem
                    {
                        Name = appName,
                        PackageName = bypassedPkg,
                        IsLocked = isLocked,
                        IsBypassed = true,
                        IconPath = hasIcon ? iconPath : null
                    });
                }
                catch
                {
                    // ignored
                }
            }

            List<AppInfoItem> sortedSnapshot;
            lock (s_cacheLock)
            {
                s_cachedApps = [.. apps.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)];
                sortedSnapshot = [.. s_cachedApps];
            }

            if (pendingIcons.Count <= 0)
            {
                return sortedSnapshot;
            }

            {
                var appsByPkg = apps.ToDictionary(a => a.PackageName, a => a, StringComparer.OrdinalIgnoreCase);
                var orderedPending = pendingIcons
                    .OrderByDescending(p => bypassed.Contains(p.pkgName))
                    .ToArray();

                _ = Task.Run(async () =>
                {
                    await Task.Delay(120).ConfigureAwait(false);
                    var batch = new List<(AppInfoItem Target, string Path)>(12);
                    foreach (var (appInfo, pkgName, iconPath) in orderedPending)
                    {
                        try
                        {
                            if (File.Exists(iconPath))
                            {
                                if (appsByPkg.TryGetValue(pkgName, out var existingTarget))
                                {
                                    batch.Add((existingTarget, iconPath));
                                }
                            }
                            else
                            {
                                using var drawable = appInfo.LoadIcon(pm);
                                if (drawable is not null)
                                {
                                    var width = Math.Clamp(drawable.IntrinsicWidth > 0 ? drawable.IntrinsicWidth : 48, 32, 56);
                                    var height = Math.Clamp(drawable.IntrinsicHeight > 0 ? drawable.IntrinsicHeight : 48, 32, 56);
                                    using var bmp = Bitmap.CreateBitmap(
                                        width,
                                        height,
                                        Bitmap.Config.Argb8888!);

                                    using var canvas = new Canvas(bmp);
                                    drawable.SetBounds(0, 0, canvas.Width, canvas.Height);
                                    drawable.Draw(canvas);

                                    await using var fs = new FileStream(iconPath, FileMode.Create, FileAccess.Write);
                                    _ = await bmp.CompressAsync(Bitmap.CompressFormat.Png!, 80, fs).ConfigureAwait(false);
                                    bmp.Recycle();

                                    if (appsByPkg.TryGetValue(pkgName, out var targetApp))
                                    {
                                        batch.Add((targetApp, iconPath));
                                    }
                                }
                            }

                            if (batch.Count < 12)
                            {
                                continue;
                            }

                            var toApply = batch.ToArray();
                            batch.Clear();
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                foreach (var (target, path) in toApply)
                                {
                                    target.IconPath = path;
                                }
                            });
                            await Task.Delay(24).ConfigureAwait(false);
                        }
                        catch
                        {
                            // ignored
                        }
                    }

                    if (batch.Count > 0)
                    {
                        var toApply = batch.ToArray();
                        batch.Clear();
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            foreach (var (target, path) in toApply)
                            {
                                target.IconPath = path;
                            }
                        });
                    }
                });
            }

            return sortedSnapshot;
        });

    //сбор установленных на устройстве обязательных российских пакетов с коротким ttl-кэшем без лишнего ipc
    private static List<string> GetInstalledMandatoryRuPackages(bool forceRefresh = false)
    {
        var now = Environment.TickCount64;
        lock (s_cacheLock)
        {
            if (!forceRefresh &&
                s_cachedMandatoryPackages is not null &&
                now - s_mandatoryCacheTicks < MandatoryCacheTtlMs)
            {
                return [.. s_cachedMandatoryPackages];
            }
        }

        List<string> mandatory = [];
        try
        {
            var pm = Application.Context.PackageManager;
            if (pm is null)
            {
                return mandatory;
            }

            var installed = pm.GetInstalledApplications(0);
            foreach (var appInfo in installed)
            {
                var pkg = appInfo.PackageName;
                if (!string.IsNullOrWhiteSpace(pkg) && SplitTunnelPolicy.IsMandatoryRuAndroidPackage(pkg))
                {
                    mandatory.Add(pkg);
                }
            }

            lock (s_cacheLock)
            {
                s_cachedMandatoryPackages = [.. mandatory];
                s_mandatoryCacheTicks = Environment.TickCount64;
            }
        }
        catch
        {
            // ignored
        }

        return mandatory;
    }

    //нормализация и обогащение списка пакетов обязательными российскими приложениями
    private static List<string> MergeWithMandatoryRuPackages(IEnumerable<string>? packages, bool forceRefreshMandatory = false)
    {
        HashSet<string> result = [with(StringComparer.OrdinalIgnoreCase)];

        if (packages is not null)
        {
            foreach (var pkg in packages)
            {
                if (string.IsNullOrWhiteSpace(pkg))
                {
                    continue;
                }

                var normalized = pkg.Equals("ru.yandex.search plugin", StringComparison.OrdinalIgnoreCase)
                    ? "ru.yandex.searchplugin"
                    : pkg.Trim();

                if (!normalized.Contains(' ', StringComparison.Ordinal) &&
                    !normalized.Contains("obxodka", StringComparison.OrdinalIgnoreCase))
                {
                    _ = result.Add(normalized);
                }
            }
        }

        foreach (var pkg in GetInstalledMandatoryRuPackages(forceRefreshMandatory))
        {
            _ = result.Add(pkg);
        }

        return [.. result];
    }

    //получение списка пакетов приложений исключенных из маршрутизации vpn
    public List<string> GetBypassedPackages() => GetBypassedPackagesCore(forceRefreshMandatory: false);

    private List<string> GetBypassedPackagesCore(bool forceRefreshMandatory)
    {
        //проверяем постоянный json файл во внутренней памяти устройства
        try
        {
            if (File.Exists(PersistentFilePath))
            {
                var json = File.ReadAllText(PersistentFilePath);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    var list = JsonSerializer.Deserialize<List<string>>(json);
                    if (list is not null)
                    {
                        return MergeWithMandatoryRuPackages(list, forceRefreshMandatory);
                    }
                }
            }
        }
        catch
        {
            // ignored
        }

        //проверяем сохраненные настройки в preferences для обратной совместимости
        if (Preferences.ContainsKey(BypassedAppsKey))
        {
            var saved = Preferences.Get(BypassedAppsKey, string.Empty);
            var list = string.IsNullOrWhiteSpace(saved)
                ? []
                : saved.Split(',', StringSplitOptions.RemoveEmptyEntries);

            var merged = MergeWithMandatoryRuPackages(list, forceRefreshMandatory);
            try
            {
                File.WriteAllText(PersistentFilePath, JsonSerializer.Serialize(merged));
                Preferences.Set(SplitInitializedKey, true);
            }
            catch
            {
                // ignored
            }

            return merged;
        }

        //обязательные рф-сервисы определяются динамически по установленным пакетам на устройстве
        var mandatoryList = MergeWithMandatoryRuPackages([], forceRefreshMandatory: true);
        SaveBypassedPackages(mandatoryList);
        return mandatoryList;
    }

    //сохранение обновленного списка пакетов приложений исключенных из vpn
    public void SaveBypassedPackages(List<string> packages)
    {
        var cleaned = MergeWithMandatoryRuPackages(packages);

        //атомарная запись в постоянный json файл через временный файл
        try
        {
            var tmpPath = $"{PersistentFilePath}.tmp";
            File.WriteAllText(tmpPath, JsonSerializer.Serialize(cleaned));
            File.Move(tmpPath, PersistentFilePath, true);
        }
        catch
        {
            // ignored
        }

        //дублирование в preferences и фиксация флага инициализации
        Preferences.Set(BypassedAppsKey, string.Join(",", cleaned));
        Preferences.Set(SplitInitializedKey, true);

        //обновление кэша в памяти
        lock (s_cacheLock)
        {
            if (s_cachedApps is null)
            {
                return;
            }

            var set = cleaned.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var app in s_cachedApps)
            {
                var isLocked = SplitTunnelPolicy.IsMandatoryRuAndroidPackage(app.PackageName);
                app.IsLocked = isLocked;
                app.IsBypassed = isLocked || set.Contains(app.PackageName);
            }
        }
    }
}
