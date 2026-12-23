namespace obxodka.Pages.Store;

public sealed partial class PaymentView
{
    private void OnCurrencyRubClicked(object? sender, EventArgs e) => SetCurrency("RUB");
    private void OnCurrencyUsdClicked(object? sender, EventArgs e) => SetCurrency("USD");
    private void OnCurrencyEurClicked(object? sender, EventArgs e) => SetCurrency("EUR");

    private void OnMethodFirstClicked(object? sender, EventArgs e) =>
        SetPaymentMethod(_selectedCurrency == "RUB" ? TariffCalculator.MethodSbp : TariffCalculator.MethodCard);

    private void OnMethodSecondClicked(object? sender, EventArgs e) =>
        SetPaymentMethod(_selectedCurrency == "RUB" ? TariffCalculator.MethodCard : TariffCalculator.MethodPayPal);


    private void OnPreset99Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 5 : 99, true, true);

    private void OnPreset250Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 7 : 250, true, true);

    private void OnPreset300Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 10 : 300, true, true);

    private void OnPreset500Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 15 : 500, true, true);

    private void OnPreset1000Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 20 : 1000, true, true);

    private void OnPreset2000Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 50 : 2000, true, true);

    private void OnPreset5000Clicked(object? sender, EventArgs e) =>
        SetCustomAmount(_selectedCurrency is "USD" or "EUR" ? 100 : 5000, true, true);

    private void SetCurrency(string currency)
    {
        _selectedCurrency = currency;
        _selectedPaymentMethod = currency == "RUB"
            ? _selectedPaymentMethod is TariffCalculator.MethodSbp or TariffCalculator.MethodCard
                ? _selectedPaymentMethod
                : TariffCalculator.MethodSbp
            : _selectedPaymentMethod is TariffCalculator.MethodCard or TariffCalculator.MethodPayPal
                ? _selectedPaymentMethod
                : TariffCalculator.MethodCard;

        UpdateCurrencySwitcherUi();
        UpdateMethodSwitcherUi();
        UpdateCurrencyCardsUi();
    }

    private void SetPaymentMethod(string method)
    {
        _selectedPaymentMethod = method;
        UpdateMethodSwitcherUi();
        UpdateCurrencyCardsUi();
        UpdateCalculatedHoursUi(_selectedCustomAmount);
    }

    private void UpdateCurrencySwitcherUi()
    {
        StyleSelectorPill(BtnCurrencyRub, _selectedCurrency == "RUB");
        StyleSelectorPill(BtnCurrencyUsd, _selectedCurrency == "USD");
        StyleSelectorPill(BtnCurrencyEur, _selectedCurrency == "EUR");
    }

    private void UpdateMethodSwitcherUi()
    {
        if (_selectedCurrency == "RUB")
        {
            BtnMethodFirst.Text = LocalizationService.Get("UiPay_MethodSbpBtn", "⚡ SBP (QR / Bank)");
            BtnMethodSecond.Text = LocalizationService.Get("UiPay_MethodRuCardBtn", "💳 RF Card");
            StyleSelectorPill(BtnMethodFirst, _selectedPaymentMethod == TariffCalculator.MethodSbp);
            StyleSelectorPill(BtnMethodSecond, _selectedPaymentMethod == TariffCalculator.MethodCard);
        }
        else
        {
            BtnMethodFirst.Text = LocalizationService.Get("UiPay_MethodGlobalCardBtn", "💳 Global / CIS Card");
            BtnMethodSecond.Text = "🅿️ PayPal";
            StyleSelectorPill(BtnMethodFirst, _selectedPaymentMethod == TariffCalculator.MethodCard);
            StyleSelectorPill(BtnMethodSecond, _selectedPaymentMethod == TariffCalculator.MethodPayPal);
        }
    }

    private static void StyleSelectorPill(Button btn, bool isActive)
    {
        var bgSurface = Application.Current?.Resources.TryGetValue("BgSurface", out var bg) == true && bg is Color bgCol
            ? bgCol
            : Color.FromArgb("#222230");
        var accent = Application.Current?.Resources.TryGetValue("Accent", out var ac) == true && ac is Color acCol
            ? acCol
            : Color.FromArgb("#60cdff");
        var textSecondary = Application.Current?.Resources.TryGetValue("TextSecondary", out var ts) == true && ts is Color tsCol
            ? tsCol
            : Color.FromArgb("#9d9da8");
        var fontBold = Application.Current?.Resources.TryGetValue("AppFontBold", out var fb) == true && fb is string fbName
            ? fbName
            : "SegoeUI-Bold";
        var fontMedium = Application.Current?.Resources.TryGetValue("AppFontMedium", out var fm) == true && fm is string fmName
            ? fmName
            : "SegoeUI-SemiBold";

        btn.BackgroundColor = isActive ? bgSurface : Colors.Transparent;
        btn.BorderColor = isActive ? accent : Colors.Transparent;
        btn.BorderWidth = isActive ? 1 : 0;
        btn.TextColor = isActive ? accent : textSecondary;
        btn.FontFamily = isActive ? fontBold : fontMedium;
    }

    private string GetSelectedMethodDisplayName() => _selectedPaymentMethod switch
    {
        TariffCalculator.MethodSbp => LocalizationService.Get("UiPay_MethodSbpShort", "SBP"),
        TariffCalculator.MethodPayPal => "PayPal",
        _ => _selectedCurrency == "RUB"
            ? LocalizationService.Get("UiPay_MethodRuCardShort", "RF Card")
            : LocalizationService.Get("UiPay_MethodCardShort", "Card")
    };

    private static string FormatPresetChip(string priceLabel, int hours) =>
        LocalizationService.Format("UiPay_PresetChipTemplate", "{0} ({1}h)", priceLabel, hours);

    private void UpdateCurrencyCardsUi()
    {
        var methodLabel = GetSelectedMethodDisplayName();

        switch (_selectedCurrency)
        {
            case "USD":
                PaymentSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_SubtitleGlobalUsd",
                    "Global payment (CIS & Worldwide): Visa/Mastercard and PayPal");
                PaymentMethodsHintLabel.Text = LocalizationService.Get(
                    "UiPay_MethodsHintGlobal",
                    "Methods: Global / CIS Card (Visa, Mastercard) • PayPal");

                Card1TitleLabel.Text = LocalizationService.Get("UiPay_StarterBonus50", "STARTER (+50%)");
                Card1PriceLabel.Text = "$5";
                Card1HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 750, 250);
                Card1SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescStarterGlobal",
                    "CIS / international bank cards or PayPal. No limits.");
                Btn300.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "$5", methodLabel);

                Card2TitleLabel.Text = LocalizationService.Get("UiPay_Optimal", "OPTIMAL");
                Card2BadgeLabel.Text = LocalizationService.Get("UiPay_Hit120", "BESTSELLER +120%");
                Card2PriceLabel.Text = "$10";
                Card2HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 2200, 1200);
                Card2SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescOptimalGlobal",
                    "Most popular plan for streaming, 4K YouTube, and gaming.");
                Btn500.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "$10", methodLabel);

                Card3TitleLabel.Text = LocalizationService.Get("UiPay_MaxVip235", "MAXIMUM (VIP x2.35)");
                Card3PriceLabel.Text = "$20";
                Card3HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 4700, 2700);
                Card3SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescMaxGlobal",
                    "Ultimate package for family and all devices (up to 5 at once).");
                Btn1000.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "$20", methodLabel);

                ChipPreset99.Text = FormatPresetChip("$5", 750);
                ChipPreset250.Text = FormatPresetChip("$7", 1050);
                ChipPreset300.Text = FormatPresetChip("$10", 2200);
                ChipPreset500.Text = FormatPresetChip("$15", 3300);
                ChipPreset1000.Text = FormatPresetChip("$20", 4700);
                ChipPreset2000.Text = FormatPresetChip("$50", 12000);
                ChipPreset5000.Text = FormatPresetChip("$100", 24000);

                CustomCurrencyUnitLabel.Text = "$";
                ConstructorSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_ConstructorSubUsd",
                    "From $5 to $100. Supports CIS/global cards (Visa, MC) and PayPal");
                CustomAmountSlider.Minimum = 5;
                CustomAmountSlider.Maximum = 100;
                SetCustomAmount(10, true, true);

                PaymentInfoNoticeLabel.Text = LocalizationService.Get(
                    "UiPay_InfoUsd",
                    "Supports PayPal and Visa/Mastercard from Europe, Kazakhstan, Uzbekistan, Armenia, Georgia, and non-sanctioned Belarus banks (international USD payments must be enabled). Belkart and sanctioned bank cards may be declined.");
                CardConstructor.IsVisible = true;
                PaymentInfoCard.IsVisible = true;
                break;
            case "EUR":
                PaymentSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_SubtitleGlobalEur",
                    "Global payment (Europe, CIS & Worldwide): Visa/Mastercard and PayPal");
                PaymentMethodsHintLabel.Text = LocalizationService.Get(
                    "UiPay_MethodsHintEur",
                    "Methods: Europe / CIS Card (Visa, Mastercard) • PayPal");

                Card1TitleLabel.Text = LocalizationService.Get("UiPay_StarterBonus50", "STARTER (+50%)");
                Card1PriceLabel.Text = "5 €";
                Card1HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 750, 250);
                Card1SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescStarterEur",
                    "European / international card or PayPal. No limits.");
                Btn300.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "5 €", methodLabel);

                Card2TitleLabel.Text = LocalizationService.Get("UiPay_Optimal", "OPTIMAL");
                Card2BadgeLabel.Text = LocalizationService.Get("UiPay_Hit120", "BESTSELLER +120%");
                Card2PriceLabel.Text = "10 €";
                Card2HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 2200, 1200);
                Card2SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescOptimalGlobal",
                    "Most popular plan for streaming, 4K YouTube, and gaming.");
                Btn500.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "10 €", methodLabel);

                Card3TitleLabel.Text = LocalizationService.Get("UiPay_MaxVip235", "MAXIMUM (VIP x2.35)");
                Card3PriceLabel.Text = "20 €";
                Card3HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 4700, 2700);
                Card3SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescMaxGlobal",
                    "Ultimate package for family and all devices (up to 5 at once).");
                Btn1000.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "20 €", methodLabel);

                ChipPreset99.Text = FormatPresetChip("5 €", 750);
                ChipPreset250.Text = FormatPresetChip("7 €", 1050);
                ChipPreset300.Text = FormatPresetChip("10 €", 2200);
                ChipPreset500.Text = FormatPresetChip("15 €", 3300);
                ChipPreset1000.Text = FormatPresetChip("20 €", 4700);
                ChipPreset2000.Text = FormatPresetChip("50 €", 12000);
                ChipPreset5000.Text = FormatPresetChip("100 €", 24000);

                CustomCurrencyUnitLabel.Text = "€";
                ConstructorSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_ConstructorSubEur",
                    "From €5 to €100. Supports Europe/CIS cards and PayPal");
                CustomAmountSlider.Minimum = 5;
                CustomAmountSlider.Maximum = 100;
                SetCustomAmount(10, true, true);

                PaymentInfoNoticeLabel.Text = LocalizationService.Get(
                    "UiPay_InfoEur",
                    "Supports PayPal and Visa/Mastercard from Europe, Kazakhstan, Uzbekistan, Armenia, Georgia, and non-sanctioned Belarus banks (international EUR payments must be enabled). Belkart and sanctioned bank cards may be declined.");
                CardConstructor.IsVisible = true;
                PaymentInfoCard.IsVisible = true;
                break;
            default:
#if ANDROID
                PaymentSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_SubtitleGooglePlay",
                    "Google Play billing — hours never expire while VPN is off");
                Btn300.Text = LocalizationService.Format("UiPay_BuyGooglePlayTemplate", "Buy for {0} (Google Play)", "300 ₽");
                Btn500.Text = LocalizationService.Format("UiPay_BuyGooglePlayTemplate", "Buy for {0} (Google Play)", "500 ₽");
                Btn1000.Text = LocalizationService.Format("UiPay_BuyGooglePlayTemplate", "Buy for {0} (Google Play)", "1000 ₽");
                CardConstructor.IsVisible = false;
                PaymentInfoCard.IsVisible = false;
#else
                var isDesktop = DeviceInfo.Idiom == DeviceIdiom.Desktop;
                PaymentSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_SubtitleRu",
                    "SBP & RF bank cards — hours never expire while VPN is off");
                Btn300.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "300 ₽", methodLabel);
                Btn500.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "500 ₽", methodLabel);
                Btn1000.Text = LocalizationService.Format("UiPay_BuyTemplate", "Buy for {0} ({1})", "1000 ₽", methodLabel);
                CardConstructor.IsVisible = isDesktop;
                PaymentInfoCard.IsVisible = isDesktop;
#endif
                PaymentMethodsHintLabel.Text = LocalizationService.Get(
                    "UiPay_MethodsHintRu",
                    "Methods: SBP (QR / RF bank) • RF Cards (Mir, Visa, MC)");

                Card1TitleLabel.Text = LocalizationService.Get("UiPay_Starter", "STARTER");
                Card1PriceLabel.Text = "300 ₽";
                Card1HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 350, 50);
                Card1SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescStarter",
                    "Great choice for getting started and everyday use.");

                Card2TitleLabel.Text = LocalizationService.Get("UiPay_Optimal", "OPTIMAL");
                Card2BadgeLabel.Text = LocalizationService.Get("UiPay_Hit50", "BESTSELLER +50%");
                Card2PriceLabel.Text = "500 ₽";
                Card2HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 750, 250);
                Card2SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescOptimalRu",
                    "Ideal for several months of active streaming and gaming.");

                Card3TitleLabel.Text = LocalizationService.Get("UiPay_MaxVip22", "MAXIMUM (VIP x2.2)");
                Card3PriceLabel.Text = "1000 ₽";
                Card3HoursLabel.Text = LocalizationService.Format("UiPay_HoursWithBonus", "{0} hours (+{1}h bonus)", 2200, 1200);
                Card3SubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_DescMaxRu",
                    "Maximum value for all your devices (up to 5 at once).");

                ChipPreset99.Text = FormatPresetChip("99 ₽", 100);
                ChipPreset250.Text = FormatPresetChip("250 ₽", 260);
                ChipPreset300.Text = FormatPresetChip("300 ₽", 350);
                ChipPreset500.Text = FormatPresetChip("500 ₽", 750);
                ChipPreset1000.Text = FormatPresetChip("1000 ₽", 2200);
                ChipPreset2000.Text = FormatPresetChip("2000 ₽", 4700);
                ChipPreset5000.Text = FormatPresetChip("5000 ₽", 12000);

                CustomCurrencyUnitLabel.Text = "₽";
                ConstructorSubtitleLabel.Text = LocalizationService.Get(
                    "UiPay_ConstructorSubRu",
                    "From 50 ₽ to 10,000 ₽. Up to +140% bonus hours from 300 ₽");
                CustomAmountSlider.Minimum = 50;
                CustomAmountSlider.Maximum = 10000;
                SetCustomAmount(300, true, true);

                PaymentInfoNoticeLabel.Text = LocalizationService.Get(
                    "UiPay_InfoRu",
                    "SBP opens a direct link to your Russian bank app. RF card verification may take 2–15 minutes; hours are credited automatically.");
                break;
        }
    }

    private (int TotalHours, int BaseHours, int BonusHours, string BadgeText) CalculateHours(int amount)
    {
        if (amount <= 0)
        {
            return (0, 0, 0, LocalizationService.Get("UiPay_BadgeZeroBonus", "0% BONUS"));
        }

        var tariff = TariffCalculator.Calculate(amount, _selectedCurrency);
        var badge = tariff.BonusPercent > 0
            ? LocalizationService.Format("UiPay_BadgePctBonus", "+{0}% BONUS", tariff.BonusPercent)
            : tariff.BonusHours > 0
                ? LocalizationService.Format("UiPay_BadgeHoursBonus", "+{0}h BONUS", tariff.BonusHours)
                : LocalizationService.Get("UiPay_BadgeNoBonus", "NO BONUS");

        return (tariff.TotalHours, tariff.BaseHours, tariff.BonusHours, badge);
    }

    private void SetCustomAmount(int amount, bool updateEntry, bool updateSlider)
    {
        var min = _selectedCurrency is "USD" or "EUR" ? 5 : 50;
        var max = _selectedCurrency is "USD" or "EUR" ? 100 : 10000;
        var clamped = Math.Clamp(amount, min, max);
        _selectedCustomAmount = clamped;

        _isUpdatingAmountControls = true;
        try
        {
            if (updateEntry)
            {
                var text = clamped.ToString(CultureInfo.InvariantCulture);
                if (CustomAmountEntry.Text != text)
                {
                    CustomAmountEntry.Text = text;
                }
            }

            if (updateSlider)
            {
                var sliderVal = Math.Clamp(clamped, (int)CustomAmountSlider.Minimum, (int)CustomAmountSlider.Maximum);
                if (Math.Abs((int)(CustomAmountSlider.Value - sliderVal)) > 0.01)
                {
                    CustomAmountSlider.Value = sliderVal;
                }
            }

            UpdateCalculatedHoursUi(clamped);
            HighlightPresetChip(clamped);
        }
        finally
        {
            _isUpdatingAmountControls = false;
        }
    }

    private void UpdateCalculatedHoursUi(int amount)
    {
        var (total, baseHours, bonus, badge) = CalculateHours(amount);
        ConstructorBonusBadge.Text = badge;
        var methodLabel = GetSelectedMethodDisplayName();
        if (_selectedCurrency is "USD" or "EUR")
        {
            CalculatedHoursLabel.Text = bonus > 0
                ? LocalizationService.Format("UiPay_CreditWithBonus", "Credit: {0} hours ({1}h base + {2}h bonus)", total, baseHours, bonus)
                : LocalizationService.Format("UiPay_CreditFxBase", "Credit: {0} hours (1 unit = 100h)", total);
            var priceText = _selectedCurrency == "USD" ? $"${amount}" : $"{amount} €";
            BtnCustomLava.Text = LocalizationService.Format("UiPay_PayBtnTemplate", "Pay {0} ({1})", priceText, methodLabel);
        }
        else
        {
            CalculatedHoursLabel.Text = bonus > 0
                ? LocalizationService.Format("UiPay_CreditWithBonus", "Credit: {0} hours ({1}h base + {2}h bonus)", total, baseHours, bonus)
                : LocalizationService.Format("UiPay_CreditRubBase", "Credit: {0} hours (1 ₽ = 1 hour)", total);
            BtnCustomLava.Text = LocalizationService.Format("UiPay_PayBtnTemplate", "Pay {0} ({1})", $"{amount} ₽", methodLabel);
        }
    }

    private void HighlightPresetChip(int amount)
    {
        var bgElevated = Application.Current?.Resources.TryGetValue("BgElevated", out var bge) == true && bge is Color bgec
            ? bgec
            : Color.FromArgb("#1e1e2d");
        var accentDim = Application.Current?.Resources.TryGetValue("AccentDim", out var ad) == true && ad is Color adc
            ? adc
            : Color.FromArgb("#2d2040");
        var borderSubtle = Application.Current?.Resources.TryGetValue("BorderSubtle", out var bs) == true && bs is Color bsc
            ? bsc
            : Color.FromArgb("#33ffffff");
        var accent = Application.Current?.Resources.TryGetValue("Accent", out var ac) == true && ac is Color acc
            ? acc
            : Color.FromArgb("#60cdff");

        if (_selectedCurrency is "USD" or "EUR")
        {
            UpdateChip(ChipPreset99, amount == 5);
            UpdateChip(ChipPreset250, amount == 7);
            UpdateChip(ChipPreset300, amount == 10);
            UpdateChip(ChipPreset500, amount == 15);
            UpdateChip(ChipPreset1000, amount == 20);
            UpdateChip(ChipPreset2000, amount == 50);
            UpdateChip(ChipPreset5000, amount == 100);
        }
        else
        {
            UpdateChip(ChipPreset99, amount == 99);
            UpdateChip(ChipPreset250, amount is 249 or 250);
            UpdateChip(ChipPreset300, amount == 300);
            UpdateChip(ChipPreset500, amount == 500);
            UpdateChip(ChipPreset1000, amount == 1000);
            UpdateChip(ChipPreset2000, amount == 2000);
            UpdateChip(ChipPreset5000, amount == 5000);
        }

        return;

        void UpdateChip(Button chip, bool isSelected)
        {
            chip.BackgroundColor = isSelected ? accentDim : bgElevated;
            chip.BorderColor = isSelected ? accent : borderSubtle;
        }
    }

    private void OnCustomAmountTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_isUpdatingAmountControls)
        {
            return;
        }

        var raw = e.NewTextValue ?? string.Empty;
        var digits = new string([.. raw.Where(char.IsDigit)]);
        if (digits != raw)
        {
            _isUpdatingAmountControls = true;
            CustomAmountEntry.Text = digits;
            _isUpdatingAmountControls = false;
        }

        if (int.TryParse(digits, out var val) && val > 0)
        {
            SetCustomAmount(val, false, true);
        }
    }

    private void OnCustomAmountSliderChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_isUpdatingAmountControls)
        {
            return;
        }

        var val = e.NewValue;
        int rounded;
        if (_selectedCurrency is "USD" or "EUR")
        {
            var step = val switch
            {
                >= 50 => 10,
                >= 20 => 5,
                _ => 1
            };
            rounded = (int)(Math.Round(val / step) * step);
            rounded = Math.Clamp(rounded, 5, 100);
        }
        else
        {
            var step = val switch
            {
                >= 2000 => 100,
                >= 1000 => 50,
                _ => 10
            };
            rounded = (int)(Math.Round(val / step) * step);
            rounded = Math.Clamp(rounded, 50, 10000);
        }

        if (rounded == _selectedCustomAmount)
        {
            return;
        }

        SetCustomAmount(rounded, true, false);
    }
}
