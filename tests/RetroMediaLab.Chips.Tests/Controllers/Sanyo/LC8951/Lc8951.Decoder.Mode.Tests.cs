using RetroMediaLab.Chips.Common.Diagnostics;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using static RetroMediaLab.Chips.Tests.Controllers.Sanyo.Lc8951SectorFixture;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951DecoderModeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void DisabledDecoderDoesNotReadOrAllocate(int profile)
    {
        var rig = new Rig(profile, control0: 0);
        rig.Input();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) rig.Input();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(0, rig.Bus.Reads);
        Assert.Equal(0, rig.Bus.Interrupts);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void MonitorPublishesRawHeadersWithoutWritingRamOrClaimingCrc(int profile)
    {
        var rig = new Rig(profile, control0: 0x80);
        byte[] before = rig.Chip.Ram.ToArray();
        rig.Input();
        Assert.Equal(before, rig.Chip.Ram.ToArray());
        Assert.Equal(rig.Bus.Sector[13], rig.Chip.ReadRegister(5));
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.Equal(1, rig.Bus.Interrupts);
        Assert.Equal(0, rig.Chip.ReadRegister(15) & 0x80);
        Assert.Equal(0, rig.Chip.ReadRegister(15) & 0x80);
        rig.Bus.Cycle = (ClockHz * 2750 + 999999) / 1000000;
        rig.Chip.AdvanceDecoder(rig.Bus.Cycle);
        Assert.NotEqual(0, rig.Chip.ReadRegister(15) & 0x80);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void WriteOnlyRunsEdcAndPublishesOnlyAfterTheBlockDeadline(int profile)
    {
        var rig = new Rig(profile, control0: 0x84);
        rig.Input();
        Assert.Equal(0, rig.Bus.Interrupts);
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
        rig.Bus.Cycle = BlockTicks - 1;
        rig.Chip.AdvanceDecoder(rig.Bus.Cycle);
        Assert.Equal(0, rig.Bus.Interrupts);
        rig.Bus.Cycle++;
        rig.Chip.AdvanceDecoder(rig.Bus.Cycle);
        Assert.Equal(1, rig.Bus.Interrupts);
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.Equal(rig.Bus.Sector, rig.Output());
        Assert.Equal(12, rig.Chip.ReadRegister(8) | (rig.Chip.ReadRegister(9) << 8));
    }

    [Fact]
    public void RepeatedCorrectionRetainsPointerAndWriteAddress()
    {
        var rig = new Rig(); rig.Input(); rig.Finish();
        byte[] expected = rig.Output();
        int pointer = rig.Chip.ReadRegister(8) | (rig.Chip.ReadRegister(9) << 8);
        int write = rig.Chip.ReadRegister(10) | (rig.Chip.ReadRegister(11) << 8);
        rig.Chip.WriteRegister(10, 0xa3);
        rig.Chip.UpdateDecoder(0);
        rig.Finish();
        Assert.Equal(pointer, rig.Chip.ReadRegister(8) | (rig.Chip.ReadRegister(9) << 8));
        Assert.Equal(write, rig.Chip.ReadRegister(10) | (rig.Chip.ReadRegister(11) << 8));
        Assert.Equal(expected, rig.Output());
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
    }

    [Fact]
    public void ResetFromDecoderInterruptCannotResumeTheOldBlock()
    {
        var rig = new Rig(); rig.Input(); rig.Bus.OnInterrupt = rig.Chip.Reset;
        rig.Finish();
        rig.Bus.Cycle += BlockTicks; rig.Chip.AdvanceDecoder(rig.Bus.Cycle);
        Assert.Equal(1, rig.Bus.Interrupts);
        Assert.Equal(0, rig.Chip.ReadRegister(12));
        Assert.True(rig.Chip.CanLoadContext(rig.Save()));
    }
    [Fact]
    public void InternalSyncKeepsMonitorInterruptsRunningWithoutAnExternalHeader()
    {
        var rig = new Rig(control0: 0xa0, control1: 0xf8);
        rig.Chip.UpdateDecoder(0);
        Assert.Equal(1, rig.Bus.Interrupts);
        Assert.Equal(0x20, rig.Chip.ReadRegister(12));
        Assert.Equal(8, rig.Chip.ReadRegister(14) & 8);
        Assert.Equal(0, rig.Chip.ReadRegister(4));
        rig.Chip.ReadRegister(15);
        rig.Bus.Cycle += BlockTicks;
        rig.Chip.UpdateDecoder(0);
        Assert.Equal(2, rig.Bus.Interrupts);
        Assert.Equal(0, rig.Bus.Reads);
    }

    [Fact]
    public void CorrectionControlsAreSampledWhenTheBufferedBlockIsProcessed()
    {
        var rig = new Rig(control0: 0xa4, control1: 0xd8);
        rig.Bus.Sector[100] ^= 0x55; rig.Input();
        rig.Chip.WriteRegister(11, 0xf0); rig.Chip.WriteRegister(10, 0xa7);
        rig.Finish();
        Assert.Equal(Sector(1), rig.Output());
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
        rig.Chip.WriteRegister(10, 0xa0);
        rig.Chip.UpdateDecoder(0);
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
    }

    [Fact]
    public void NextSectorBoundaryCannotOverwriteThePendingBlock()
    {
        var rig = new Rig(); rig.Bus.Sector[100] ^= 0x55; rig.Input();
        rig.Bus.Sector = Sector(1); rig.Bus.Sector[14] = 1;
        rig.Bus.Cycle = BlockTicks - 1; rig.Input();
        Assert.Equal(Sector(1), rig.Output());
        Assert.Equal(1, rig.Bus.Interrupts);
        Assert.True(rig.Chip.CanLoadContext(rig.Save()));
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(1, true, false)]
    [InlineData(0, false, true)]
    [InlineData(1, true, true)]
    public void RepeatedCorrectionCatchesUpWithoutPublishingExpiredInterrupts(int profile, bool expired, bool busClockLags)
    {
        var rig = new Rig(profile);
        rig.Input(); rig.Finish();
        rig.Chip.ReadRegister(15);
        rig.Chip.WriteRegister(10, 0xa3);
        rig.Chip.UpdateDecoder(0);
        int pulseTicks = (ClockHz * 1800 + 999999) / 1000000;
        int observed = 5 * BlockTicks + (expired ? pulseTicks : 0);
        if (!busClockLags) rig.Bus.Cycle = observed;
        rig.Chip.AdvanceDecoder(observed);
        Assert.Equal(expired ? 1 : 2, rig.Bus.Interrupts);
        rig.Bus.Cycle = 5 * BlockTicks + pulseTicks;
        rig.Chip.AdvanceDecoder(rig.Bus.Cycle);
        Assert.Equal(BlockTicks - pulseTicks, rig.Chip.CyclesUntilDecoderEvent(rig.Bus.Cycle, int.MaxValue));
        Assert.True(rig.Chip.CanLoadContext(rig.Save()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void RepeatedCatchUpStopsWhenInterruptCallbackResetsAndRearmsDecoder(int profile)
    {
        var rig = new Rig(profile);
        rig.Input(); rig.Finish(); rig.Chip.ReadRegister(15);
        rig.Chip.WriteRegister(10, 0xa3); rig.Chip.UpdateDecoder(0);
        rig.Bus.OnInterrupt = () =>
        {
            rig.Bus.OnInterrupt = null;
            rig.Chip.Reset(); rig.Bus.Cycle = 0;
            rig.Chip.WriteRegister(1, 0x20);
            rig.Chip.WriteRegister(10, 0xa7);
            rig.Chip.WriteRegister(11, 0xd0);
            rig.Input();
        };
        rig.Bus.Cycle = 5 * BlockTicks;
        rig.Chip.AdvanceDecoder(rig.Bus.Cycle);
        Assert.Equal(2, rig.Bus.Interrupts);
        Assert.Equal(0, rig.Bus.Cycle);
        Assert.Equal(BlockTicks, rig.Chip.CyclesUntilDecoderEvent(0, int.MaxValue));
        Assert.Equal(0, rig.Chip.ReadRegister(12));
        Assert.True(rig.Chip.CanLoadContext(rig.Save()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(74)]
    public void ClockBelowOneTickPerBlockIsRejected(int frequency)
    {
        var error = Assert.Throws<ChipException>(() => new Lc8951(new Bus { ClockFrequency = frequency }));
        Assert.Equal(ChipError.InvalidConfiguration, error.Error);
    }

    [Fact]
    public void MinimumClockStillAdvancesRepeatedCorrection()
    {
        var rig = new Rig(clockFrequency: 75);
        rig.Input(); rig.Chip.WriteRegister(10, 0xa3);
        rig.Bus.Cycle = 5; rig.Chip.AdvanceDecoder(5);
        Assert.Equal(1, rig.Bus.Interrupts);
        Assert.Equal(1, rig.Chip.CyclesUntilDecoderEvent(5, int.MaxValue));
    }

}
