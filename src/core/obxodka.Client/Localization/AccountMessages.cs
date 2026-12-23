namespace obxodka.Client.Localization;

//пользовательские сообщения и тексты ошибок управления аккаунтом и устройствами
public static class AccountMessages
{
    public static string LoadDevicesFailed =>
        LocalizationService.Get("Acct_LoadDevicesFailed", "Failed to load devices list.");

    public static string ConnectionProblem =>
        LocalizationService.Get("Acct_ConnectionProblem", "Connection problem.");

    public static string CannotDeleteCurrentDevice =>
        LocalizationService.Get("Acct_CannotDeleteCurrentDevice", "Cannot remove the current device.");

    public static string DeleteDeviceTitle =>
        LocalizationService.Get("Acct_DeleteDeviceTitle", "Delete");

    public static string DeleteDeviceConfirm =>
        LocalizationService.Get("Acct_DeleteDeviceConfirm", "Delete this device?");

    public static string RemoveDeviceFailed =>
        LocalizationService.Get("Acct_RemoveDeviceFailed", "Failed to remove device.");

    public static string ActiveNow =>
        LocalizationService.Get("Acct_ActiveNow", "Active now");

    public static string LoginRequired =>
        LocalizationService.Get("Acct_LoginRequired", "Please sign in first.");

    public static string DeleteAccountConfirm =>
        LocalizationService.Get("Acct_DeleteAccountConfirm", "Delete account permanently? This action cannot be undone.");

    public static string DeleteAccountSuccess =>
        LocalizationService.Get("Acct_DeleteAccountSuccess", "Account deleted successfully.");

    public static string DeleteAccountFailed =>
        LocalizationService.Get("Acct_DeleteAccountFailed", "Failed to delete account.");

    public static string NoServerConnection =>
        LocalizationService.Get("Acct_NoServerConnection", "No connection to server.");

    public static string DeletingProgress =>
        LocalizationService.Get("Acct_DeletingProgress", "DELETING...");

    public static string DeleteAccountButton =>
        LocalizationService.Get("Acct_DeleteAccountButton", "DELETE ACCOUNT");

    public static string ReferralCopiedTitle =>
        LocalizationService.Get("Acct_ReferralCopiedTitle", "Copied");

    public static string ReferralCodePrompt =>
        LocalizationService.Get("Acct_ReferralCodePrompt", "Enter a promo code or friend's referral code.");

    public static string PromoActivatedSuccess =>
        LocalizationService.Get("Acct_PromoActivatedSuccess", "Code activated successfully!");

    public static string PromoActivateFailed =>
        LocalizationService.Get("Acct_PromoActivateFailed", "Failed to activate code.");

    public static string AdBlockDisabled =>
        LocalizationService.Get("Acct_AdBlockDisabled", "Ad and tracker filtering is disabled");

    public static string AttentionTitle =>
        LocalizationService.Get("Acct_AttentionTitle", "Attention");

    public static string SuccessTitle =>
        LocalizationService.Get("Acct_SuccessTitle", "Success");

    public static string ErrorTitle =>
        LocalizationService.Get("Acct_ErrorTitle", "Error");

    public static string ButtonOk =>
        LocalizationService.Get("Acct_ButtonOk", "OK");

    public static string ButtonCancel =>
        LocalizationService.Get("Acct_ButtonCancel", "Cancel");

    public static string ButtonConfirmYes =>
        LocalizationService.Get("Acct_ButtonConfirmYes", "Yes");

    public static string ButtonConfirmDelete =>
        LocalizationService.Get("Acct_ButtonConfirmDelete", "Yes, delete");

    public static string ReferralCopiedMessage(string code) =>
        LocalizationService.Format("Acct_ReferralCopiedMessage", "Your referral code {0} has been copied to clipboard.", code);
}
