namespace obxodka.Client.Localization;

//пользовательские сообщения и тексты экранов настроек и разделения трафика
public static class SettingsMessages
{
    public static string SpeedTestBtnStart =>
        LocalizationService.Get("Set_SpeedTestBtnStart", "TEST");

    public static string SpeedTestBtnStop =>
        LocalizationService.Get("Set_SpeedTestBtnStop", "STOP");

    public static string SpeedTestConnecting =>
        LocalizationService.Get("Set_SpeedTestConnecting", "Connecting and measuring ping...");

    public static string SpeedTestStarting =>
        LocalizationService.Get("Set_SpeedTestStarting", "Starting speed test...");

    public static string SpeedTestFailed =>
        LocalizationService.Get("Set_SpeedTestFailed", "Test failed (check network)");

    public static string LoadAppsFailed =>
        LocalizationService.Get("Set_LoadAppsFailed", "Failed to load apps.");

    public static string AddExeFailed =>
        LocalizationService.Get("Set_AddExeFailed", "Failed to add .exe file.");

    public static string InvalidDomainOrIp =>
        LocalizationService.Get("Set_InvalidDomainOrIp", "Please enter a valid domain or IP address.");

    public static string RuleAlreadyExists =>
        LocalizationService.Get("Set_RuleAlreadyExists", "Rule already exists.");

    public static string DeleteRuleConfirm =>
        LocalizationService.Get("Set_DeleteRuleConfirm", "Delete this rule?");

    public static string DeleteRuleTitle =>
        LocalizationService.Get("Set_DeleteRuleTitle", "Delete rule");

    public static string VpnDisconnectRequired =>
        LocalizationService.Get("Set_VpnDisconnectRequired", "Disconnect VPN to edit the apps list.");

    public static string ResetRulesConfirm =>
        LocalizationService.Get("Set_ResetRulesConfirm", "Reset all VPN bypass rules for apps?");

    public static string ResetRulesTitle =>
        LocalizationService.Get("Set_ResetRulesTitle", "Reset");

    public static string ButtonReset =>
        LocalizationService.Get("Set_ButtonReset", "Reset");
}
