namespace obxodka.Client.Localization;

//пользовательские сообщения и тексты экранов магазина тем и оплаты
public static class StoreMessages
{
    public static string PaymentSuccessTitle =>
        LocalizationService.Get("Store_PaymentSuccessTitle", "Success");

    public static string PaymentSuccessBody =>
        LocalizationService.Get("Store_PaymentSuccessBody", "Payment successful! Your balance has been topped up.");

    public static string PaymentSuccessHours =>
        LocalizationService.Get("Store_PaymentSuccessHours", "Payment successful! Hours have been added to your balance.");

    public static string PaymentPendingTitle =>
        LocalizationService.Get("Store_PaymentPendingTitle", "Pending");

    public static string PaymentPendingBody =>
        LocalizationService.Get("Store_PaymentPendingBody", "Payment is being processed by Google Play.");

    public static string PaymentVerifyError =>
        LocalizationService.Get(
            "Store_PaymentVerifyError",
            "Server connection error while crediting hours. Ensure internet is active and press the button again.");

    public static string ThemeAppliedSuccess =>
        LocalizationService.Get("Store_ThemeAppliedSuccess", "Theme applied successfully!");

    public static string ThemeApplyFailed =>
        LocalizationService.Get("Store_ThemeApplyFailed", "Failed to apply theme.");

    public static string ThemeResetConfirm =>
        LocalizationService.Get("Store_ThemeResetConfirm", "Reset theme to default?");

    public static string ThemeDeletedSuccess =>
        LocalizationService.Get("Store_ThemeDeletedSuccess", "Theme deleted.");
}
