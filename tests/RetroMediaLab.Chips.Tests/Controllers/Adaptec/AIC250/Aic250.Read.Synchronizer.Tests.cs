using Aic250WriteEncoder = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services.Aic250WriteEncoder;
using Aic250ReadSynchronizer = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadSynchronizer;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC250;

public sealed class Aic250ReadSynchronizerTests
{
    [Fact]
    public void ReadGateReleaseClearsAcquisitionWithoutResettingTheWritePath()
    {
        var chip = new Aic250();
        var reference = new Aic250WriteEncoder();
        Zeros(chip.ClockReadSynchronization, 96);
        Assert.True(Mark(chip.ClockReadSynchronization));
        for (int bit = 0; bit < 5; bit++)
            Assert.Equal(reference.ClockBit(true, bit == 2), chip.ClockWriteBit(true, bit == 2));
        chip.SetReadGate(false);
        for (int bit = 0; bit < 16; bit++)
            Assert.Equal(reference.ClockBit((bit & 1) != 0, false), chip.ClockWriteBit((bit & 1) != 0, false));
        Assert.False(Mark(chip.ClockReadSynchronization));
        Zeros(chip.ClockReadSynchronization, 96);
        Assert.True(Mark(chip.ClockReadSynchronization));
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
        Zeros(reader.ClockCell, zeroBits);
        Assert.Equal(expected, Mark(reader.ClockCell));
    }

    [Fact]
    public void AcquiredAddressMarkStaysLatchedUntilReadGateFalls()
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader.ClockCell, 96);
        Assert.True(Mark(reader.ClockCell));
        Zeros(reader.ClockCell, 96);
        Assert.False(Mark(reader.ClockCell));
        reader.ClockCell(false, false);
        Zeros(reader.ClockCell, 96);
        Assert.True(Mark(reader.ClockCell));
    }

    [Fact]
    public void ExpiredWindowReturnsToOscillatorForFourByteTimes()
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader.ClockCell, 128 + 32 + 96);
        Assert.True(Mark(reader.ClockCell));
    }

    [Fact]
    public void OnesBeforeQualificationRestartAcquisition()
    {
        var reader = new Aic250ReadSynchronizer();
        Zeros(reader.ClockCell, 40);
        reader.ClockCell(false, true);
        reader.ClockCell(true, true);
        Zeros(reader.ClockCell, 40);
        Assert.False(Mark(reader.ClockCell));
        Zeros(reader.ClockCell, 96);
        Assert.True(Mark(reader.ClockCell));
    }

    private static void Zeros(System.Func<bool, bool, bool> clockCell, int bits)
    {
        for (var bit = 0; bit < bits; bit++)
        {
            Assert.False(clockCell(true, true));
            Assert.False(clockCell(false, true));
        }
    }

    private static bool Mark(System.Func<bool, bool, bool> clockCell)
    {
        var found = false;
        for (var bit = 15; bit >= 0; bit--)
            found |= clockCell((0x4489 & (1 << bit)) != 0, true);
        return found;
    }
}
