#if ANDROID
using Android.Gms.Tasks;
using Android.Runtime;
using Xamarin.Google.MLKit.Vision.Barcode.Common;
using Xamarin.Google.MLKit.Vision.CodeScanner;
using Exception = Java.Lang.Exception;
using Object = Java.Lang.Object;

namespace obxodka.Services;

//сканирование qr кодов через системный google play code scanner без запроса разрешений камеры
[SupportedOSPlatform("android30.0")]
[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
public sealed class AndroidQrScannerService : IQrScannerService
{
    //поддерживается на устройствах с сервисами google play
    public bool IsSupported => true;

    //запуск нативного окна сканирования qr кодов google play services
    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
        Justification = "listeners are retained by Google Play Services Task")]
    public async Task<string?> ScanQrCodeAsync()
    {
        var activity = Platform.CurrentActivity
                       ?? throw new InvalidOperationException(LocalizationService.Get("UiPlat_QrNoActivity", "App window is unavailable to start scanner."));
        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            using var optionsBuilder = new GmsBarcodeScannerOptions.Builder();
            _ = optionsBuilder.SetBarcodeFormats(Barcode.FormatQrCode);
            _ = optionsBuilder.EnableAutoZoom();
            using var options = optionsBuilder.Build();

            var scanner = GmsBarcodeScanning.GetClient(activity, options);

            _ = scanner.StartScan()
                .AddOnSuccessListener(new SuccessListener(tcs))
                .AddOnFailureListener(new FailureListener(tcs))
                .AddOnCanceledListener(new CanceledListener(tcs));

            return await tcs.Task;
        }
        catch (System.Exception ex)
        {
            var msg = ex.Message;
            if (msg.Contains("Waiting for the Barcode UI module", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("CODE_SCANNER_UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    LocalizationService.Get("UiPlat_QrPlayDownloading", "Scanner module is downloading from Google Play. Try again in a minute."),
                    ex);
            }

            if (msg.Contains("API_NOT_AVAILABLE", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("Google Play Services", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(AuthMessages.QrNoGoogleServicesHint, ex);
            }

            throw;
        }
    }

    //обработчик успешного распознавания qr кода
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    private sealed class SuccessListener(TaskCompletionSource<string?> tcs) : Object, IOnSuccessListener
    {
        public void OnSuccess(Object? result)
        {
            var barcode = result as Barcode ?? result?.JavaCast<Barcode>();
            var raw = barcode?.RawValue ?? barcode?.DisplayValue;
            _ = tcs.TrySetResult(raw);
        }
    }

    //обработчик ошибки или недоступности модуля сканера
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    private sealed class FailureListener(TaskCompletionSource<string?> tcs) : Object, IOnFailureListener
    {
        public void OnFailure(Exception? e)
        {
            var msg = e?.Message ?? string.Empty;
            var error = msg.Contains("Waiting for the Barcode UI module", StringComparison.OrdinalIgnoreCase) ||
                        msg.Contains("CODE_SCANNER_UNAVAILABLE", StringComparison.OrdinalIgnoreCase)
                ? LocalizationService.Get("UiPlat_QrPlayDownloading", "Scanner module is downloading from Google Play. Try again in a minute.")
                : msg.Contains("API_NOT_AVAILABLE", StringComparison.OrdinalIgnoreCase) ||
                  msg.Contains("Google Play Services", StringComparison.OrdinalIgnoreCase)
                    ? AuthMessages.QrNoGoogleServicesHint
                    : string.IsNullOrWhiteSpace(msg)
                        ? LocalizationService.Get("UiPlat_QrStartError", "Failed to start QR code scanner.")
                        : msg;

            _ = tcs.TrySetException(new InvalidOperationException(error));
        }
    }

    //обработчик закрытия окна сканера пользователем
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    private sealed class CanceledListener(TaskCompletionSource<string?> tcs) : Object, IOnCanceledListener
    {
        public void OnCanceled() =>
            _ = tcs.TrySetResult(null);
    }
}
#endif
