namespace obxodka.Helpers;

//форматирование времени и секунд для отображения таймеров подписки и соединения
public static class TimeFormatHelper
{
    //перевод секунд в формат часов минут секунд или короткий таймер
    public static string FormatSeconds(long seconds, bool verbose = true)
    {
        if (seconds <= 0)
        {
            return verbose ? LocalizationService.Get("Fmt_DurationZero", "0h 00m 00s") : "00:00";
        }

        var ts = TimeSpan.FromSeconds(seconds);
        return verbose
            ? ts.TotalHours >= 1
                ? LocalizationService.Format("Fmt_DurationHms", "{0}h {1:D2}m {2:D2}s", (int)ts.TotalHours, ts.Minutes, ts.Seconds)
                : LocalizationService.Format("Fmt_DurationMs", "{0:D2}m {1:D2}s", ts.Minutes, ts.Seconds)
            : ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}
