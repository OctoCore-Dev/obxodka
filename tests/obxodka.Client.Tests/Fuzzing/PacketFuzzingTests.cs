namespace obxodka.Client.Tests.Fuzzing;

[Trait("Category", "Fuzzing")]
[Trait("Category", "Unit")]
public class PacketFuzzingTests
{
    [Fact]
    public void FuzzMorphFramingWithRandomSizesNeverCorruptsMemory()
    {
        for (var i = 0; i < 500; i++)
        {
            var packetSize = Random.Shared.Next(1, 1200);
            var sample = new byte[packetSize];
            Random.Shared.NextBytes(sample);

            var packed = MorphFraming.Pack(MorphFraming.CmdData, sample, out var totalLen);
            Assert.NotNull(packed);
            Assert.True(totalLen >= MorphFraming.HeaderSize + sample.Length);

            Assert.True(MorphFraming.TryDecodeHeader(packed.AsSpan(0, MorphFraming.HeaderSize), out var decTotal, out var decPayload,
                out var cmd, out _));
            Assert.Equal(totalLen, decTotal);
            Assert.Equal(sample.Length, decPayload);
            Assert.Equal(MorphFraming.CmdData, cmd);

            ArrayPool<byte>.Shared.Return(packed);
        }
    }
}
