using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC250;

public sealed class Aic250ReadSynchronizerTests
{
    [Fact]
    public void ReadGateReleaseClearsAcquisitionWithoutResettingTheWritePath()
    {
        var chip = new Aic250();
        var reference = new Aic250WriteEncoder();
        Zeros(chip.ReadSynchronizer, 96);
        Assert.True(Mark(chip.ReadSynchronizer));
        for (int bit = 0; bit < 5; bit++)
            Assert.Equal(reference.ClockBit(true, bit == 2), chip.WriteEncoder.ClockBit(true, bit == 2));
        chip.SetReadGate(false);
        for (int bit = 0; bit < 16; bit++)
            Assert.Equal(reference.ClockBit((bit & 1) != 0, false), chip.WriteEncoder.ClockBit((bit & 1) != 0, false));
        Assert.False(Mark(chip.ReadSynchronizer));
        Zeros(chip.ReadSynchronizer, 96);
        Assert.True(Mark(chip.ReadSynchronizer));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(16, false)]
    [InlineData(55, false)]
    [InlineData(64, true)]
    [InlineData(96, true)]
    [InlineData(120, true)]
    [InlineData(128, false)]
    public void AddressMarkRequiresTheQualifiedSearchWindow(int zeroBits, bool expected)
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader, zeroBits);
        Assert.Equal(expected, Mark(reader));
    }

    [Fact]
    public void AcquiredAddressMarkStaysLatchedUntilReadGateFalls()
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader, 96);
        Assert.True(Mark(reader));
        Zeros(reader, 96);
        Assert.False(Mark(reader));
        reader.ClockCell(false, false);
        Zeros(reader, 96);
        Assert.True(Mark(reader));
    }

    [Fact]
    public void ExpiredWindowReturnsToOscillatorForFourByteTimes()
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader, 128 + 32 + 96);
        Assert.True(Mark(reader));
    }

    [Fact]
    public void OnesBeforeQualificationRestartAcquisition()
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader, 40);
        reader.ClockCell(false, true);
        reader.ClockCell(true, true);
        Zeros(reader, 40);
        Assert.False(Mark(reader));
        Zeros(reader, 96);
        Assert.True(Mark(reader));
    }

    private static void Zeros(Aic250ReadSynchronizer reader, int bits)
    {
        for (var bit = 0; bit < bits; bit++)
        {
            Assert.False(reader.ClockCell(true, true));
            Assert.False(reader.ClockCell(false, true));
        }
    }

    private static bool Mark(Aic250ReadSynchronizer reader)
    {
        var found = false;
        for (var bit = 15; bit >= 0; bit--)
            found |= reader.ClockCell((0x4489 & (1 << bit)) != 0, true);
        return found;
    }
}
