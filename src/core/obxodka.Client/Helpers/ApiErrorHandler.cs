namespace obxodka.Helpers;

//обработка и перевод ошибок api и сетевых сбоев для отображения пользователю
public static class ApiErrorHandler
{
    private static readonly string[] s_sslErrors =
    [
        "SSL connection could not be established",
        "SslHandshakeException",
        "The remote certificate is invalid",
        "Schannel"
    ];

    private static readonly string[] s_networkErrors =
    [
        "host is known", "unreachable", "socket", "connection refused", "timed out", "canceled", "unresolved",
        "отклонил", "разорвал", "неизвестен", "тайм-аут", "недоступен", "подключение"
    ];

    private static readonly string[] s_badGatewayErrors = ["<html", "<!DOCTYPE", "Bad Gateway", "502", "504"];
    private static readonly string[] s_serverErrors = ["500", "Internal Server Error"];

    private static readonly string[] s_registrationTakenKeywords = ["занят", "уже существует"];
    private static readonly string[] s_registrationDuplicateDeviceKeywords = ["unique constraint", "duplicate key", "Hwid", "23505"];

    private static readonly string[] s_unauthorizedKeywords = ["Unauthorized", "401"];
    private static readonly string[] s_deviceLimitKeywords = ["limit", "device"];
    private static readonly string[] s_bannedKeywords = ["banned"];

    //разбор общих системных ошибок сокетов и tls
    private static string ParseCommonSystemError(ReadOnlySpan<char> error)
    {
        return ContainsAny(error, s_sslErrors)
            ? LocalizationService.Get(
                "Err_SslBlocked",
                "Secure connection error. Please disable another VPN, AdGuard, or antivirus as they block traffic.")
            : ContainsAny(error, s_networkErrors)
                ? LocalizationService.Get(
                    "Err_NetworkUnreachable",
                    "No connection to server. Check your internet connection or disable local VPN/AdGuard.")
                : ContainsAny(error, s_badGatewayErrors)
                    ? LocalizationService.Get(
                        "Err_BadGateway",
                        "Server temporarily unavailable (502/504). Please try again later.")
                    : ContainsAny(error, s_serverErrors)
                        ? LocalizationService.Get(
                            "Err_InternalServer",
                            "A server error occurred (500). Please try again later.")
                        : string.Empty;
    }

    //разбор ошибок регистрации пользователя
    public static string ParseRegistrationError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return LocalizationService.Get("Err_ServerTryLater", "Server error. Please try again later.");
        }

        var span = error.AsSpan();
        var commonError = ParseCommonSystemError(span);
        return !string.IsNullOrEmpty(commonError)
            ? commonError
            : ContainsAny(span, s_registrationTakenKeywords)
                ? LocalizationService.Get("Err_EmailTaken", "This Email is already taken.")
                : ContainsAny(span, s_registrationDuplicateDeviceKeywords)
                    ? LocalizationService.Get("Err_DuplicateDevice", "An account is already registered on this device. Please sign in.")
                    : ExtractMessageFromJson(error, LocalizationService.Get("Err_UnknownRegistration", "Unknown registration error"));
    }

    //разбор ошибок входа в систему
    public static string ParseLoginError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return LocalizationService.Get("Err_InvalidCredentials", "Invalid email or password");
        }

        var span = error.AsSpan();
        var commonError = ParseCommonSystemError(span);
        return !string.IsNullOrEmpty(commonError)
            ? commonError
            : ContainsAny(span, s_unauthorizedKeywords)
                ? LocalizationService.Get("Err_Unauthorized", "Account not found or wrong password")
                : ContainsAny(span, s_deviceLimitKeywords)
                    ? LocalizationService.Get("Err_DeviceLimit", "Device limit reached (max 3)")
                    : ContainsAny(span, s_bannedKeywords)
                        ? LocalizationService.Get("Err_AccountBanned", "Your account is blocked")
                        : ExtractMessageFromJson(error, LocalizationService.Format("Err_AuthFailedPrefix", "Sign-in error: {0}", error));
    }

    //разбор общих ошибок запроса с запасным сообщением
    public static string ParseGeneralError(string? error, string? fallbackMessage = null)
    {
        var resolvedFallback = fallbackMessage ?? LocalizationService.Get("Err_Unexpected", "An unexpected error occurred");
        if (string.IsNullOrWhiteSpace(error))
        {
            return resolvedFallback;
        }

        var commonError = ParseCommonSystemError(error.AsSpan());
        return !string.IsNullOrEmpty(commonError)
            ? commonError
            : ExtractMessageFromJson(error, resolvedFallback);
    }

    //проверка наличия ключевых слов в строке
    private static bool ContainsAny(ReadOnlySpan<char> source, ReadOnlySpan<string> keywords)
    {
        foreach (var keyword in keywords)
        {
            if (source.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    //извлечение текста ошибки из json ответа
    private static string ExtractMessageFromJson(string error, string fallbackMessage)
    {
        var trimmed = error.TrimStart();
        if (!trimmed.StartsWith('{'))
        {
            return fallbackMessage;
        }

        try
        {
            using var json = JsonDocument.Parse(error);
            var root = json.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("message", out var msgProp) && msgProp.GetString() is { Length: > 0 } msg)
                {
                    return msg;
                }

                if (root.TryGetProperty("error", out var errProp) && errProp.GetString() is { Length: > 0 } err)
                {
                    return err;
                }

                if (root.TryGetProperty("title", out var titleProp) && titleProp.GetString() is { Length: > 0 } title)
                {
                    return title;
                }
            }
        }
        catch (JsonException)
        {
            //ответ ошибки не является валидным json
        }

        return fallbackMessage;
    }
}
