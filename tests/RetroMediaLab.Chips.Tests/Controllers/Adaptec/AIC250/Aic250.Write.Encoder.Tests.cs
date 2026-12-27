using Aic250WriteEncoder = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services.Aic250WriteEncoder;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;
namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC250;

public sealed class Aic250WriteEncoderTests
{
    [Fact]
    public void WamSuppressesOnlyTheSelectedFollowingClock()
    {
        for (var ring = 0; ring < 7; ring++)
        {
            var encoder = new Aic250WriteEncoder();
            var normal = (ushort)0xaaaa;
            var expected = (ushort)(normal & ~(1 << (15 - (ring + 1) * 2)));
            Assert.Equal(expected, EncodeByte(encoder, 0, (byte)(1 << ring)));
        }
    }

    [Fact]
    public void ResetClearsPipelineAndPreviousDataAndMark()
    {
        var encoder = new Aic250WriteEncoder();
        for (var bit = 0; bit < 8; bit++) encoder.ClockBit(true, true);
        encoder.Reset();
        for (var bit = 0; bit < Aic250WriteEncoderConstants.DelayBits; bit++)
            Assert.Equal(0, encoder.ClockBit(false, false));
        Assert.Equal(2, encoder.ClockBit(false, false));
    }

    private static ushort EncodeByte(Aic250WriteEncoder encoder, byte value, byte mark = 0)
    {
        ushort result = 0;
        for (var bit = 0; bit < 8 + Aic250WriteEncoderConstants.DelayBits; bit++)
        {
            var pair = encoder.ClockBit(bit < 8 && (value & (1 << (7 - bit))) != 0,
                bit < 8 && (mark & (1 << bit)) != 0);
            if (bit >= Aic250WriteEncoderConstants.DelayBits) result = (ushort)((result << 2) | pair);
        }
        return result;
    }
}
