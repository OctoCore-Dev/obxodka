namespace obxodka.Shared.Logging;

//запись логов в один файл client.log с лимитом 1 мб
public static class AppLogger
{
    private const long MaxLogFileBytes = 1 * 1024 * 1024; //1 мб максимум на диске

    private static readonly Channel<LogItem> s_channel =
        Channel.CreateBounded<LogItem>(new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    private static readonly Lock s_lock = new();
    private static readonly Lock s_writerLock = new();
    private static readonly List<string> s_recentLogs = [with(250)];
    private static StreamWriter? s_writer;
    private static string s_logDir = string.Empty;
    private static bool s_isInitialized;
    private static long s_currentFileBytes;

    static AppLogger() => Initialize();

    public static string LogFilePath { get; private set; } = string.Empty;
    public static string CrashLogFilePath { get; private set; } = string.Empty;

    public static void Initialize()
    {
        lock (s_lock)
        {
            if (s_isInitialized)
            {
                return;
            }

            s_isInitialized = true;

            SetupPaths();
            _ = Task.Run(ProcessLogQueueAsync);
            RegisterGlobalExceptionHooks();
        }
    }

    private static void SetupPaths()
    {
        try
        {
            s_logDir = TelemetryFilter.IsTestEnvironment
                ? Path.Join(Path.GetTempPath(), "obxodka_test_logs")
                : Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "obxodka", "logs");
            _ = Directory.CreateDirectory(s_logDir);

            LogFilePath = Path.Join(s_logDir, "client.log");
            CrashLogFilePath = Path.Join(s_logDir, "crash.log");

            var shouldTruncate = false;
            if (File.Exists(LogFilePath))
            {
                var fi = new FileInfo(LogFilePath);
                shouldTruncate = fi.Length > MaxLogFileBytes;
            }

            lock (s_writerLock)
            {
                OpenWriterLocked(shouldTruncate);
            }

            LogPass($"[SESSION] Новая сессия запущена: {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Console.Error.WriteLine($"[AppLogger] Ошибка инициализации логгера: {ex.Message}");
        }
    }

    //открытие файла лога с совместным доступом и безопасным резервным именем при блокировке другим процессом
    private static void OpenWriterLocked(bool truncateExisting)
    {
        var primaryPath = Path.Join(s_logDir, "client.log");
        if (TryAssignLogWriterLocked(primaryPath, truncateExisting))
        {
            return;
        }

        //если client.log заблокирован другим процессом без FileShare.Write, пишем в отдельный файл процесса
        var fallbackPath = Path.Join(s_logDir, $"client-{Environment.ProcessId}.log");
        _ = TryAssignLogWriterLocked(fallbackPath, truncateExisting);
    }

    //попытка открыть поток записи лога с разрешением чтения, записи и удаления другим процессам
    private static bool TryAssignLogWriterLocked(string path, bool truncateExisting)
    {
        if (truncateExisting && File.Exists(path))
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                //если файл открыт читателем, попробуем открыть поток на дозапись ниже
            }
        }

        if (TryOpenFileStream(path, truncateExisting ? FileMode.Create : FileMode.Append))
        {
            return true;
        }

        return truncateExisting && TryOpenFileStream(path, FileMode.Append);
    }

    //открытие файлового потока лога и привязка к s_writer без утечки дескриптора
    private static bool TryOpenFileStream(string path, FileMode mode)
    {
        try
        {
            var fs = new FileStream(path, mode, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            s_currentFileBytes = fs.Length;
            s_writer = new StreamWriter(fs, Encoding.UTF8)
            {
                AutoFlush = false
            };
            LogFilePath = path;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    //фоновая обработка очереди записей
    private static async Task ProcessLogQueueAsync()
    {
        var reader = s_channel.Reader;
        var flushCounter = 0;

        while (await reader.WaitToReadAsync().ConfigureAwait(false))
        {
            while (reader.TryRead(out var item))
            {
                WriteEntry(item);
                flushCounter++;
            }

            if (flushCounter > 0)
            {
                FlushRecentLogsToFile();
                flushCounter = 0;
            }
        }
    }

    //запись строки в файл логов
    private static void WriteEntry(LogItem item)
    {
        try
        {
            var line = $"[{item.Timestamp:HH:mm:ss.fff}] [{item.Level}] {item.Message}";

            lock (s_writerLock)
            {
                if (s_writer is null)
                {
                    return;
                }

                s_writer.WriteLine(line);
                s_currentFileBytes += Encoding.UTF8.GetByteCount(line) + 2;

                //сброс буфера если размер файла превысил 1 мб
                if (s_currentFileBytes > MaxLogFileBytes)
                {
                    var oldWriter = s_writer;
                    s_writer = null;
                    try
                    {
                        oldWriter.Flush();
                        oldWriter.Dispose();
                    }
                    catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
                    {
                        //подавление ошибки закрытия старого потока при ротации
                    }

                    OpenWriterLocked(truncateExisting: true);
                }
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            //подавление ошибки форматирования строки лога
        }
    }

    //добавление в кольцевой буфер последних логов для экрана
    private static void AddToRecentLogs(string line)
    {
        lock (s_lock)
        {
            if (s_recentLogs.Count >= 250)
            {
                s_recentLogs.RemoveAt(0);
            }

            s_recentLogs.Add(line);
        }
    }

    //запись обычной строки в лог
    public static void Log(string message) => LogPass(message);

    //запись успешных операций
    public static void LogPass(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var item = new LogItem(DateTime.Now, "PASS", message);
        AddToRecentLogs($"[{item.Timestamp:HH:mm:ss.fff}] [PASS] {message}");
        _ = s_channel.Writer.TryWrite(item);
    }

    //запись отладочных сообщений
    public static void LogDebug(string message, Exception? ex = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var item = new LogItem(DateTime.Now, "DEBUG", ex != null ? $"{message} | {ex.Message}" : message);
        AddToRecentLogs($"[{item.Timestamp:HH:mm:ss.fff}] [DEBUG] {item.Message}");
        _ = s_channel.Writer.TryWrite(item);
    }

    //запись предупреждений
    public static void LogWarning(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var item = new LogItem(DateTime.Now, "WARN", message);
        AddToRecentLogs($"[{item.Timestamp:HH:mm:ss.fff}] [WARN] {message}");
        _ = s_channel.Writer.TryWrite(item);
        ForwardToTelemetry("WARN", message, null);
    }

    //запись ошибок в журнал логов
    public static void LogError(string message, Exception? ex = null) =>
        LogErrorInternal(message, ex, "ERROR");

    //запись фатального падения процесса в crash.log
    //форматирование полного стека исключения с разворачиванием AggregateException
    internal static string FormatExceptionDetails(Exception ex)
    {
        if (ex is AggregateException agg)
        {
            var flat = agg.Flatten();
            if (flat.InnerExceptions.Count == 1)
            {
                return flat.InnerExceptions[0].ToString();
            }

            if (flat.InnerExceptions.Count > 1)
            {
                var sb = new StringBuilder();
                _ = sb.Append(CultureInfo.InvariantCulture, $"AggregateException ({flat.InnerExceptions.Count} inner):");
                for (var i = 0; i < flat.InnerExceptions.Count; i++)
                {
                    _ = sb.Append(CultureInfo.InvariantCulture, $"\n--- Inner[{i}] ---\n{flat.InnerExceptions[i]}");
                }

                return sb.ToString();
            }
        }

        return ex.ToString();
    }

    public static void LogCrash(string message, Exception? ex = null)
    {
        LogErrorInternal(message, ex, "FATAL");
        try
        {
            var fullMessage = ex != null
                ? $"{message} | Exception: {FormatExceptionDetails(ex)}"
                : message;
            var crashEntry = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff UTC}] [FATAL CRASH] {fullMessage}\n";
            AppendSharedText(CrashLogFilePath, crashEntry);
        }
        catch (Exception logEx) when (logEx is not OutOfMemoryException)
        {
            //подавление ошибки записи аварийного лога на диск
        }
    }

    //дозапись текста в файл с разрешением параллельного чтения и записи
    internal static void AppendSharedText(string path, string content)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        using var fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        using var sw = new StreamWriter(fs, Encoding.UTF8);
        sw.Write(content);
    }

    //внутренняя запись ошибки с единой пересылкой в телеметрию и sentry
    private static void LogErrorInternal(string message, Exception? ex, string telemetryLevel)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var fullMessage = ex != null
            ? $"{message} | Exception: {FormatExceptionDetails(ex)}"
            : message;

        var item = new LogItem(DateTime.Now, "ERROR", fullMessage);
        AddToRecentLogs($"[{item.Timestamp:HH:mm:ss.fff}] [ERROR] {fullMessage}");
        _ = s_channel.Writer.TryWrite(item);
        ForwardToTelemetry(telemetryLevel, message, ex);
    }

    //пересылка предупреждений, ошибок и сбоев в серверный шлюз sentry без блокировки вызывающего потока
    private static void ForwardToTelemetry(string level, string message, Exception? ex)
    {
        if (TelemetryFilter.IsTestEnvironment)
        {
            return;
        }

        if (message.Contains("[TELEMETRY", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("api/Vpn/telemetry", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var platformTag = OperatingSystem.IsWindows()
            ? "WINDOWS"
            : OperatingSystem.IsAndroid()
                ? "ANDROID"
                : "CLIENT";
        var formatted = $"[{platformTag}] [{level}] {message}";
        TelemetryService.Instance.EnqueueError(formatted, ex);
    }

    //получение последних строк для интерфейса
    public static string GetRecentLogs(int maxLines = 150)
    {
        lock (s_lock)
        {
            if (s_recentLogs.Count == 0)
            {
                return "Журнал логов пока пуст.";
            }

            var start = Math.Max(0, s_recentLogs.Count - maxLines);
            var count = s_recentLogs.Count - start;
            return string.Join(Environment.NewLine, s_recentLogs.Skip(start).Take(count));
        }
    }

    //принудительный сброс буфера на диск
    public static void FlushRecentLogsToFile()
    {
        try
        {
            lock (s_writerLock)
            {
                s_writer?.Flush();
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            //подавление ошибки сброса буфера логера
        }
    }

    //перехват необработанных сбоев приложения
    private static void RegisterGlobalExceptionHooks()
    {
        try
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                LogCrash($"[UNHANDLED DOMAIN EXCEPTION] {ex?.Message ?? e.ExceptionObject?.ToString()}", ex);
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                e.SetObserved();
                var flat = e.Exception.Flatten();
                var primary = flat.InnerExceptions.Count == 1 ? flat.InnerExceptions[0] : flat;
                LogCrash($"[UNOBSERVED TASK EXCEPTION] {primary.GetType().Name}: {primary.Message}", primary);
            };
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            //подавление ошибки регистрации глобальных хуков исключений
        }
    }

    //открытие файла лога в системе
    public static void OpenLogFile()
    {
        try
        {
            FlushRecentLogsToFile();
            if (!string.IsNullOrEmpty(LogFilePath) && File.Exists(LogFilePath) && OperatingSystem.IsWindows())
            {
                _ = Process.Start(new ProcessStartInfo
                {
                    FileName = LogFilePath,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            //подавление ошибки запуска внешнего процесса просмотра логов
        }
    }

    private readonly record struct LogItem(DateTime Timestamp, string Level, string Message);
}
