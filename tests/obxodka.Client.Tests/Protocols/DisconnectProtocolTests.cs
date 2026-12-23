namespace obxodka.Client.Tests.Protocols;

[Collection("GlobalStaticState")]
[Trait("Category", "Protocol")]
[Trait("Category", "Unit")]
public class DisconnectProtocolTests
{
    [Fact]
    public void ObxodkaFramingEncodesAndDecodesDisconnectCommand()
    {
        var frame = ObxodkaFraming.Pack(ObxodkaFraming.CmdDisconnect, ReadOnlySpan<byte>.Empty, out var totalLen);
        Assert.True(ObxodkaFraming.TryDecodeHeader(frame.AsSpan(0, ObxodkaFraming.HeaderSize), out var decodedTotal, out var decodedPayload,
            out var cmd, out _));
        Assert.Equal(ObxodkaFraming.CmdDisconnect, cmd);
        Assert.Equal(0, decodedPayload);
        Assert.Equal(totalLen, decodedTotal);
        ArrayPool<byte>.Shared.Return(frame);
    }

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(45, "00:45")]
    [InlineData(125, "02:05")]
    [InlineData(3665, "01:01:05")]
    [InlineData(7325, "02:02:05")]
    public void TimeFormatHelperFormatsSecondsCorrectly(long seconds, string expectedShort)
    {
        var formatted = TimeFormatHelper.FormatSeconds(seconds, false);
        Assert.Equal(expectedShort, formatted);
    }

    [Theory]
    [InlineData(0, "0ч 00м 00с")]
    [InlineData(45, "00м 45с")]
    [InlineData(125, "02м 05с")]
    [InlineData(3665, "1ч 01м 05с")]
    public void TimeFormatHelperFormatsVerboseSecondsCorrectly(long seconds, string expectedVerbose)
    {
        using var _ = LocalizationService.UseCultureScope("ru");
        var formatted = TimeFormatHelper.FormatSeconds(seconds);
        Assert.Equal(expectedVerbose, formatted);
    }

    [Theory]
    [InlineData(0, "0h 00m 00s")]
    [InlineData(45, "00m 45s")]
    [InlineData(125, "02m 05s")]
    [InlineData(3665, "1h 01m 05s")]
    public void TimeFormatHelperFormatsVerboseSecondsInEnglishCorrectly(long seconds, string expectedVerbose)
    {
        using var _ = LocalizationService.UseCultureScope("en");
        var formatted = TimeFormatHelper.FormatSeconds(seconds);
        Assert.Equal(expectedVerbose, formatted);
    }
}
