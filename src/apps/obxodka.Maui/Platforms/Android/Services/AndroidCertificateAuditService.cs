using Android.Content;
using Android.Provider;
using Java.Security;
using Javax.Net.Ssl;
using X509Certificate = Java.Security.Cert.X509Certificate;

namespace obxodka.Services;

//аудит системного и пользовательского хранилищ сертификатов android на наличие mitm-сертификатов
public sealed class AndroidCertificateAuditService(Context context) : ICertificateAuditService
{
    private static readonly string[] s_suspiciousPatterns =
    [
        "Russian Trusted",
        "Минцифры",
        "Головной удостоверяющий центр",
        "Russian Root CA",
        "National Certification Authority",
        "Министерство цифрового развития"
    ];

    //удаление пользовательского сертификата на android программно ограничено системой безопасности
    public Task<bool> TryRemoveUserCertificateAsync(string thumbprint) => Task.FromResult(false);

    //проверка наличия подозрительных корневых сертификатов в keystore
    public Task<CertificateAuditResult> CheckCertificatesAsync()
    {
        try
        {
            var keyStore = KeyStore.GetInstance("AndroidCAStore");
            if (keyStore is not null)
            {
                keyStore.Load(null, null);
                var aliases = keyStore.Aliases();
                while (aliases?.HasMoreElements == true)
                {
                    var alias = aliases.NextElement()?.ToString();
                    if (alias is null)
                    {
                        continue;
                    }

                    var cert = keyStore.GetCertificate(alias);
                    if (cert is not X509Certificate x509)
                    {
                        continue;
                    }

                    var issuer = x509.IssuerDN?.Name ?? string.Empty;
                    var subject = x509.SubjectDN?.Name ?? string.Empty;

                    if (!s_suspiciousPatterns.Any(pattern => issuer.Contains(pattern, StringComparison.OrdinalIgnoreCase) ||
                                                             subject.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    var name = ExtractCommonName(subject) ?? "Russian Trusted Root CA";
                    var isUser = alias.StartsWith("user:", StringComparison.OrdinalIgnoreCase);
                    var details = isUser
                        ? LocalizationService.Get("UiPlat_CertUserStoreAndroid", "Installed in 'User certificates'")
                        : LocalizationService.Get("UiPlat_CertSystemStoreAndroid", "Found in Android system store");

                    return Task.FromResult(new CertificateAuditResult(true, name, alias, details));
                }
            }

            var tmf = TrustManagerFactory.GetInstance(TrustManagerFactory.DefaultAlgorithm);
            tmf?.Init((KeyStore?)null);
            var trustManagers = tmf?.GetTrustManagers();
            if (trustManagers is not null)
            {
                foreach (var tm in trustManagers)
                {
                    if (tm is not IX509TrustManager x509Tm)
                    {
                        continue;
                    }

                    var accepted = x509Tm.GetAcceptedIssuers();
                    if (accepted is null)
                    {
                        continue;
                    }

                    foreach (var cert in accepted)
                    {
                        var issuer = cert.IssuerDN?.Name ?? string.Empty;
                        var subject = cert.SubjectDN?.Name ?? string.Empty;

                        if (!s_suspiciousPatterns.Any(pattern => issuer.Contains(pattern, StringComparison.OrdinalIgnoreCase) ||
                                                                 subject.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        var name = ExtractCommonName(subject) ?? "Russian Trusted Root CA";
                        return Task.FromResult(new CertificateAuditResult(
                            true,
                            name,
                            null,
                            LocalizationService.Get("UiPlat_CertTrustedStore", "Found in trusted stores")));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"[AndroidCertificateAuditService] Check error: {ex.Message}", ex);
        }

        return Task.FromResult(new CertificateAuditResult(false, null, null, null));
    }

    //открытие системных настроек безопасности и хранилища сертификатов android
    public Task OpenCertificateSettingsAsync()
    {
        try
        {
            using var intent = new Intent("android.settings.CREDENTIAL_STORAGE");
            _ = intent.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(intent);
        }
        catch
        {
            try
            {
                using var fallbackIntent = new Intent(Settings.ActionSecuritySettings);
                _ = fallbackIntent.AddFlags(ActivityFlags.NewTask);
                context.StartActivity(fallbackIntent);
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[AndroidCertificateAuditService] Failed to open settings: {ex.Message}", ex);
            }
        }

        return Task.CompletedTask;
    }

    //извлечение имени общего сертификата из строки dn
    private static string? ExtractCommonName(string dn)
    {
        return dn.Split(',')
            .Select(static part => part.Trim())
            .FirstOrDefault(static trimmed => trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))?[3..];
    }
}
