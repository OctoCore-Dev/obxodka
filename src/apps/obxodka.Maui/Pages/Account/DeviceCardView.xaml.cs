namespace obxodka.Pages.Account;

//карточка активного устройства в списке профиля
public sealed partial class DeviceCardView
{
    private bool _isCurrentDevice;

    public DeviceCardView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event EventHandler? RemoveClicked;

    private void OnLoaded(object? sender, EventArgs e)
    {
        LocalizationService.LanguageChanged -= OnLanguageChanged;
        LocalizationService.LanguageChanged += OnLanguageChanged;
    }

    private void OnUnloaded(object? sender, EventArgs e) =>
        LocalizationService.LanguageChanged -= OnLanguageChanged;

    private void OnLanguageChanged() =>
        MainThread.BeginInvokeOnMainThread(() => SetIsCurrentDevice(_isCurrentDevice));

    //обновление фона карточки под цвет темы
    public void UpdateCardOpacity(Color bgSurface) =>
        CardBorder.BackgroundColor = bgSurface;

    //подсветка текущего устройства и скрытие кнопки удаления
    public void SetIsCurrentDevice(bool isCurrent)
    {
        _isCurrentDevice = isCurrent;
        DeleteBtn.IsVisible = !isCurrent;
        CurrentDeviceBadge.IsVisible = isCurrent;

        if (BindingContext is DeviceItem device)
        {
            LastActiveLabel.Text = isCurrent
                ? AccountMessages.ActiveNow
                : LocalizationService.Format(
                    "UiDev_ActiveAt",
                    "Active: {0}",
                    device.LastActive.ToLocalTime().ToString("dd.MM.yyyy HH:mm", LocalizationService.CurrentCulture));
        }

        CardBorder.ClearValue(Border.StrokeProperty);
        CardBorder.SetDynamicResource(Border.StrokeProperty, isCurrent ? "Primary" : "BorderSubtle");
        CardBorder.StrokeThickness = isCurrent ? 1.5 : 1.0;
    }

    //клик по кнопке отзыва сессии устройства
    private void OnRemoveDeviceClicked(object? sender, TappedEventArgs e)
    {
        _ = DeleteIcon.PlayIconWiggleAsync(18);
        RemoveClicked?.Invoke(this, EventArgs.Empty);
    }
}
