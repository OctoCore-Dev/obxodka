namespace obxodka.Client.Localization;

//пользовательские сообщения и тексты ошибок экрана авторизации
public static class AuthMessages
{
    public static string QrDesktopHint =>
        LocalizationService.Get(
            "Auth_QrDesktopHint",
            "Camera QR scanning is supported on Android. On PC, use the 6-digit code or paste the link from clipboard.");

    public static string QrInvalidPayload =>
        LocalizationService.Get("Auth_QrInvalidPayload", "QR code does not contain Obxodka VPN auth data.");

    public static string QrScanFailed =>
        LocalizationService.Get("Auth_QrScanFailed", "Failed to scan QR code.");

    public static string QrScannerUnavailableTitle =>
        LocalizationService.Get("Auth_QrScannerUnavailableTitle", "QR scanner unavailable");

    public static string QrNoGoogleServicesHint =>
        LocalizationService.Get(
            "Auth_QrNoGoogleServicesHint",
            "Google Play Services are unavailable on this device, so camera QR scanning will not work.\n\nPlease sign in using the 6-digit code from your email.");

    public static string ClipboardEmpty =>
        LocalizationService.Get("Auth_ClipboardEmpty", "Clipboard is empty.");

    public static string ClipboardNoCode =>
        LocalizationService.Get("Auth_ClipboardNoCode", "No 6-digit code found in clipboard.");

    public static string ClipboardReadFailed =>
        LocalizationService.Get("Auth_ClipboardReadFailed", "Failed to read clipboard.");

    public static string EnterValidEmail =>
        LocalizationService.Get("Auth_EnterValidEmail", "Please enter a valid Email.");

    public static string EnterSixDigitCode =>
        LocalizationService.Get("Auth_EnterSixDigitCode", "Please enter the 6-digit code.");

    public static string EmailRequired =>
        LocalizationService.Get("Auth_EmailRequired", "Email is missing. Please go back.");

    public static string ConnectionError =>
        LocalizationService.Get("Auth_ConnectionError", "Server connection error.");

    public static string CodeVerificationFailed =>
        LocalizationService.Get("Auth_CodeVerificationFailed", "Failed to verify code.");

    public static string GetCodeButton =>
        LocalizationService.Get("Auth_GetCodeButton", "Get code");

    public static string VerifyCodeButton =>
        LocalizationService.Get("Auth_VerifyCodeButton", "Sign in");
}
