namespace obxodka.Client.Tests.Services;

public sealed class SeasonalEventHelperTests
{
    private static readonly TimeSpan s_ekbOffset = TimeSpan.FromHours(5);

    [Theory]
    [InlineData(2026, 3, 1, 0, 0, SeasonalPhase.None, "default", false)]
    [InlineData(2026, 10, 14, 23, 59, SeasonalPhase.None, "default", false)]
    [InlineData(2026, 10, 15, 0, 0, SeasonalPhase.Halloween, "halloween", false)]
    [InlineData(2026, 11, 5, 23, 59, SeasonalPhase.Halloween, "halloween", false)]
    [InlineData(2026, 11, 6, 0, 0, SeasonalPhase.None, "default", false)]
    [InlineData(2026, 11, 30, 23, 59, SeasonalPhase.None, "default", false)]
    [InlineData(2026, 12, 1, 0, 0, SeasonalPhase.Winter, "winter", true)]
    [InlineData(2026, 12, 31, 23, 59, SeasonalPhase.Winter, "winter", true)]
    [InlineData(2027, 1, 1, 0, 0, SeasonalPhase.NewYear, "newyear", true)]
    [InlineData(2027, 1, 14, 23, 59, SeasonalPhase.NewYear, "newyear", true)]
    [InlineData(2027, 1, 15, 0, 0, SeasonalPhase.Winter, "winter", true)]
    [InlineData(2027, 2, 28, 23, 59, SeasonalPhase.Winter, "winter", true)]
    [InlineData(2028, 2, 29, 23, 59, SeasonalPhase.Winter, "winter", true)]
    [InlineData(2028, 3, 1, 0, 0, SeasonalPhase.None, "default", false)]
    public void Resolve_ReturnsExpectedPhaseAndAssetsAcrossYearBoundaries(
        int year, int month, int day, int hour, int minute,
        SeasonalPhase expectedPhase, string expectedIconKey, bool expectedSnow)
    {
        var dt = new DateTimeOffset(year, month, day, hour, minute, 0, s_ekbOffset);

        var profile = SeasonalEventHelper.Resolve(dt);

        Assert.Equal(expectedPhase, profile.Phase);
        Assert.Equal(expectedIconKey, profile.IconKey);
        Assert.Equal(expectedSnow, profile.HasSnowOverlay);
        Assert.True(profile.NextTransitionAt > dt);
    }

    [Fact]
    public void Resolve_GeneratesUniqueSeasonKeysEveryYear_AndSharesWinterKeyAcrossDecJan()
    {
        var dec2026 = SeasonalEventHelper.Resolve(new DateTimeOffset(2026, 12, 5, 10, 0, 0, s_ekbOffset));
        var jan2027Late = SeasonalEventHelper.Resolve(new DateTimeOffset(2027, 1, 20, 10, 0, 0, s_ekbOffset));
        var ny2027 = SeasonalEventHelper.Resolve(new DateTimeOffset(2027, 1, 1, 0, 0, 0, s_ekbOffset));
        var ny2028 = SeasonalEventHelper.Resolve(new DateTimeOffset(2028, 1, 1, 0, 0, 0, s_ekbOffset));

        Assert.Equal("winter-2026-2027", dec2026.SeasonKey);
        Assert.Equal("winter-2026-2027", jan2027Late.SeasonKey);
        Assert.Equal("newyear-2027", ny2027.SeasonKey);
        Assert.Equal("newyear-2028", ny2028.SeasonKey);
        Assert.NotEqual(ny2027.SeasonKey, ny2028.SeasonKey);
    }

    [Fact]
    public void Resolve_PreloadsNewYearThemeInDecember_AndOffersItOnNewYear()
    {
        var dec = SeasonalEventHelper.Resolve(new DateTimeOffset(2026, 12, 10, 12, 0, 0, s_ekbOffset));
        var ny = SeasonalEventHelper.Resolve(new DateTimeOffset(2027, 1, 1, 0, 0, 1, s_ekbOffset));
        var feb = SeasonalEventHelper.Resolve(new DateTimeOffset(2027, 2, 10, 12, 0, 0, s_ekbOffset));

        Assert.Equal(SeasonalEventHelper.OfficialNewYearThemeId, dec.PreloadThemeId);
        Assert.False(dec.ShouldOfferTheme);

        Assert.True(ny.ShouldOfferTheme);
        Assert.Equal(SeasonalEventHelper.OfficialNewYearThemeId, ny.OfficialThemeId);
        Assert.Equal("С Новым годом! Включить новогоднюю тему?", ny.ThemeOfferMessage);

        Assert.Null(feb.PreloadThemeId);
        Assert.False(feb.ShouldOfferTheme);
    }

    [Fact]
    public void ResolveEffectiveAssets_UsesUnifiedIconAcrossSplashLogoWindowAndAndroid()
    {
        var winter = SeasonalEventHelper.Resolve(new DateTimeOffset(2026, 12, 5, 9, 0, 0, s_ekbOffset));
        var newYear = SeasonalEventHelper.Resolve(new DateTimeOffset(2027, 1, 1, 0, 0, 0, s_ekbOffset));

        Assert.Equal("app_logo_winter.png", SeasonalEventHelper.ResolveEffectiveLogoAsset(winter, null));
        Assert.Equal("app_logo_winter.png", SeasonalEventHelper.ResolveEffectiveSplashAsset(winter, null));

        Assert.Equal("app_logo_newyear.png", SeasonalEventHelper.ResolveEffectiveLogoAsset(newYear, null));
        Assert.Equal("app_logo_newyear.png", SeasonalEventHelper.ResolveEffectiveSplashAsset(newYear, null));

        //если сезонные эффекты выключены пользователем — возвращаются стандартные иконки
        Assert.Equal("app_logo.png", SeasonalEventHelper.ResolveEffectiveLogoAsset(winter, null, seasonalEnabled: false));
        Assert.Equal("splash_logo.png", SeasonalEventHelper.ResolveEffectiveSplashAsset(winter, null, seasonalEnabled: false));

        //если вручную выбрана новогодняя тема летом — используется новогодняя иконка
        var summer = SeasonalEventHelper.Resolve(new DateTimeOffset(2027, 7, 15, 12, 0, 0, s_ekbOffset));
        Assert.Equal("app_logo_newyear.png", SeasonalEventHelper.ResolveEffectiveLogoAsset(summer, "new-year"));
        Assert.Equal("app_logo_halloween.png", SeasonalEventHelper.ResolveEffectiveLogoAsset(summer, "halloween-2026"));
    }

    [Fact]
    public void MidnightCelebration_OnlyTriggersFromWinterToNewYear()
    {
        Assert.True(SeasonalEventHelper.IsMidnightCelebrationTransition(SeasonalPhase.Winter, SeasonalPhase.NewYear));
        Assert.False(SeasonalEventHelper.IsMidnightCelebrationTransition(SeasonalPhase.None, SeasonalPhase.Winter));
        Assert.False(SeasonalEventHelper.IsMidnightCelebrationTransition(SeasonalPhase.NewYear, SeasonalPhase.Winter));
    }

    [Fact]
    public void ComputeDelayUntilNextCheck_TargetsMidnightAccurately()
    {
        var almostMidnight = new DateTimeOffset(2026, 12, 31, 23, 59, 55, s_ekbOffset);
        var profile = SeasonalEventHelper.Resolve(almostMidnight);

        var delay = SeasonalEventHelper.ComputeDelayUntilNextCheck(almostMidnight, profile);

        Assert.InRange(delay.TotalSeconds, 5.0, 5.5);
    }

    [Fact]
    public void ResolveUserLocalNow_RespectsOriginalTimeZoneWhenValid_AndFallsBackSafely()
    {
        var utc = new DateTimeOffset(2026, 12, 31, 19, 0, 0, TimeSpan.Zero);

        var ekb = SeasonalEventHelper.ResolveUserLocalNow(utc, "Ekaterinburg Standard Time");
        if (ekb.Offset == TimeSpan.FromHours(5))
        {
            Assert.Equal(2027, ekb.Year);
            Assert.Equal(1, ekb.Month);
            Assert.Equal(1, ekb.Day);
        }

        var fallback = SeasonalEventHelper.ResolveUserLocalNow(utc, "Invalid/Zone_Name_That_Does_Not_Exist");
        Assert.Equal(utc.ToLocalTime(), fallback);
    }
}
