using System.Diagnostics;
using Avalonia;

namespace obxodka.Avalonia;

internal static class Program
{
    private const string AppId = "obxodka.Avalonia";

    [STAThread]
    public static int Main(string[] args)
    {
        if (OperatingSystem.IsLinux() && !HasDisplayServer())
        {
            Console.Error.WriteLine(
                "Obxodka: графическое окружение не обнаружено (не заданы WAYLAND_DISPLAY и DISPLAY). " +
                "Запустите приложение в активной Wayland- или X11/XWayland-сессии.");
            return 1;
        }

        if (ShouldEnableTrace())
        {
            Trace.Listeners.Add(new ConsoleTraceListener());
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new X11PlatformOptions
            {
                RenderingMode =
                [
                    X11RenderingMode.Egl,
                    X11RenderingMode.Glx,
                    X11RenderingMode.Software
                ]
            })
            .With(new WaylandPlatformOptions
            {
                AppId = AppId,
                UseDmabufSwapchain = ResolveDmabufOption()
            });

        var forcedBackend = Environment.GetEnvironmentVariable("OBXODKA_DISPLAY_BACKEND");
        if (OperatingSystem.IsLinux())
        {
            if (string.Equals(forcedBackend, "wayland", StringComparison.OrdinalIgnoreCase))
            {
                builder.UseWayland();
            }
            else if (string.Equals(forcedBackend, "x11", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), "x11", StringComparison.OrdinalIgnoreCase))
            {
            }
            else
            {
                builder.UseWaylandWithFallback();
            }
        }

        return builder
            .WithInterFont()
            .LogToTrace();
    }

    private static bool HasDisplayServer() =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ||
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY"));

    private static bool? ResolveDmabufOption()
    {
        var value = Environment.GetEnvironmentVariable("OBXODKA_WAYLAND_DMABUF");
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim() switch
            {
                "1" or "true" or "TRUE" or "yes" or "YES" => true,
                "0" or "false" or "FALSE" or "no" or "NO" => false,
                "auto" or "AUTO" => null,
                _ => null
            };
        }

        // dmabuf включаем только для проприетарного NVIDIA; на GNOME/Plasma/AMD/Intel/VM — auto (null)
        return IsProprietaryNvidiaSession() ? true : null;
    }

    private static bool IsProprietaryNvidiaSession()
    {
        if (!OperatingSystem.IsLinux() || !File.Exists("/proc/driver/nvidia/version"))
        {
            return false;
        }

        if (string.Equals(Environment.GetEnvironmentVariable("__GLX_VENDOR_LIBRARY_NAME"), "nvidia", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Environment.GetEnvironmentVariable("GBM_BACKEND"), "nvidia-drm", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!Directory.Exists("/sys/class/drm"))
        {
            return false;
        }

        try
        {
            var hasNvidia = false;
            var hasOtherGpu = false;
            foreach (var cardDir in Directory.EnumerateDirectories("/sys/class/drm", "card*"))
            {
                var vendorPath = Path.Join(cardDir, "device", "vendor");
                if (!File.Exists(vendorPath))
                {
                    continue;
                }

                var vendor = File.ReadAllText(vendorPath).Trim();
                if (string.Equals(vendor, "0x10de", StringComparison.OrdinalIgnoreCase))
                {
                    hasNvidia = true;
                }
                else if (vendor.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    hasOtherGpu = true;
                }
            }

            return hasNvidia && !hasOtherGpu;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool ShouldEnableTrace()
    {
#if DEBUG
        return true;
#else
        var trace = Environment.GetEnvironmentVariable("OBXODKA_TRACE");
        return string.Equals(trace, "1", StringComparison.Ordinal) ||
               string.Equals(trace, "true", StringComparison.OrdinalIgnoreCase);
#endif
    }
}
