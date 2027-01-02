using obxodka.Platforms.Linux.Daemon;

namespace obxodka.Avalonia.Services;

// запуск привилегированного демона obxodkad через нативное окно Polkit (pkexec)
internal static class LinuxPrivilegeHelper
{
    public static string? FindDaemonBinary()
    {
        var baseDir = AppContext.BaseDirectory;
        var cwd = Environment.CurrentDirectory;
        string[] candidates =
        [
            Path.Join(baseDir, "obxodkad"),
            "/usr/lib/obxodka-desktop/obxodkad",
            Path.GetFullPath(Path.Join(baseDir, "..", "..", "obxodka.Daemon", "debug", "obxodkad")),
            Path.GetFullPath(Path.Join(baseDir, "..", "..", "obxodka.Daemon", "release", "obxodkad")),
            Path.Join(cwd, "artifacts", "bin", "obxodka.Daemon", "debug", "obxodkad"),
            Path.Join(cwd, "artifacts", "bin", "obxodka.Daemon", "release", "obxodkad")
        ];

        return candidates.FirstOrDefault(File.Exists);
    }

    public static async Task<(bool Ok, string? ErrorMessage)> StartDaemonWithPolkitAsync(
        ObxodkaDaemonClient client,
        CancellationToken ct = default)
    {
        if (!OperatingSystem.IsLinux())
        {
            return (false, "Поддерживается только на Linux.");
        }

        var daemonPath = FindDaemonBinary();
        if (daemonPath is null)
        {
            return (false, "Не найден сервис obxodkad. Пересоберите проект obxodka.Daemon или переустановите пакет obxodka-desktop.");
        }

        var pkexecPath = FindExecutable("pkexec");
        if (pkexecPath is null)
        {
            return (false, $"Не найден pkexec. Запустите сервис вручную: sudo \"{daemonPath}\"");
        }

        var setsidPath = FindExecutable("setsid") ?? "/usr/bin/setsid";
        var ownerUid = LinuxPeerCredentials.GetUid().ToString(CultureInfo.InvariantCulture);
        var dotnetRoot = ResolveDotnetRoot();

        var psi = new ProcessStartInfo
        {
            FileName = pkexecPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        // передаём DOTNET_ROOT (pkexec его сбрасывает), чтобы dev-сборка obxodkad нашла .NET в ~/.dotnet;
        // stdio демона перенаправляем в /dev/null, чтобы ReadToEndAsync не зависал на pipe
        psi.ArgumentList.Add("/bin/sh");
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add("if [ -n \"$4\" ]; then export DOTNET_ROOT=\"$4\"; fi; exec \"$1\" -f \"$2\" --owner-uid \"$3\" </dev/null >/dev/null 2>&1");
        psi.ArgumentList.Add("obxodka-launch");
        psi.ArgumentList.Add(setsidPath);
        psi.ArgumentList.Add(daemonPath);
        psi.ArgumentList.Add(ownerUid);
        psi.ArgumentList.Add(dotnetRoot);

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null)
            {
                return (false, "Не удалось запустить pkexec.");
            }

            var stderrTask = proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            var stderr = (await stderrTask.ConfigureAwait(false)).Trim();

            if (proc.ExitCode == 126)
            {
                return (false, "Запрос прав отменён пользователем.");
            }

            if (proc.ExitCode != 0)
            {
                var detail = string.IsNullOrWhiteSpace(stderr)
                    ? $"код {proc.ExitCode}. Проверьте, что запущен Polkit-агент (polkit-gnome / hyprpolkitagent / kde-polkit)."
                    : stderr;
                return (false, $"Не удалось запустить obxodkad: {detail}");
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            return (false, $"Ошибка запуска pkexec: {ex.Message}");
        }

        // ждём поднятия Unix-сокета obxodkad (до 4 секунд)
        for (var i = 0; i < 20; i++)
        {
            var ping = await client.PingAsync(ct).ConfigureAwait(false);
            if (ping is { Ok: true, HasNetAdmin: true })
            {
                return (true, null);
            }

            await Task.Delay(200, ct).ConfigureAwait(false);
        }

        return (false, "obxodkad был запущен, но сокет не ответил вовремя.");
    }

    private static string ResolveDotnetRoot()
    {
        var envRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrWhiteSpace(envRoot) && Directory.Exists(envRoot))
        {
            return envRoot;
        }

        var userDotnet = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet");
        return Directory.Exists(userDotnet) ? userDotnet : string.Empty;
    }

    private static string? FindExecutable(string nameOrPath)
    {
        if (Path.IsPathRooted(nameOrPath))
        {
            return File.Exists(nameOrPath) ? nameOrPath : null;
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv))
        {
            return null;
        }

        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = Path.Join(dir, nameOrPath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
