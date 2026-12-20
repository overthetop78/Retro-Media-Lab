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

namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC010;

public sealed class Aic010ClocksTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BufferReceivesOnlyDrivenUsefulFallingEdgesWhileIdlePhasesStillAdvance(bool reference)
    {
        var clocks = new Aic010Clocks();
        clocks.SelectReference(reference);
        var falls = 0;
        clocks.BufferClockFell += () =>
        {
            Assert.False(clocks.ClockA);
            falls++;
            if (falls == 2) clocks.SetBufferClockRequired(false, false);
        };
        Advance(clocks, reference, 32);
        Assert.Equal(0, falls);
        clocks.SetBufferClockRequired(true, false);
        Advance(clocks, !reference, 256);
        Assert.Equal(0, falls);
        clocks.WriteControl(0x08);
        Advance(clocks, reference, 32);
        Assert.Equal(0, falls);
        clocks.WriteControl(0);
        Advance(clocks, reference, 32);
        Assert.Equal(2, falls);
        Assert.True(clocks.ClockA);
        Advance(clocks, reference, 256);
        Assert.Equal(2, falls);
        Assert.True(clocks.ClockA);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TransferNotificationsFollowRequestsPulseReleaseResetAndSourceSwitch(bool reference)
    {
        var clocks = new Aic010Clocks();
        clocks.SelectReference(reference);
        var levels = new List<bool>();
        clocks.TransferPendingChanged += pending => { Assert.Equal(clocks.TransferPending, pending); levels.Add(pending); };
        Assert.True(clocks.TryRequestTransfer());
        Assert.False(clocks.TryRequestTransfer());
        Advance(clocks, !reference, 256);
        Assert.Equal(new[] { true }, levels);
        Advance(clocks, reference, 32);
        Assert.Equal(new[] { true, false }, levels);
        Advance(clocks, reference, 256);
        Assert.Equal(2, levels.Count);
        Assert.True(clocks.TryRequestTransfer());
        clocks.ResetPhase(); clocks.ResetPhase();
        Assert.Equal(new[] { true, false, true, false }, levels);
        Assert.True(clocks.TryRequestTransfer());
        Advance(clocks, reference, 3);
        Assert.False(clocks.ClockB);
        clocks.SelectReference(!reference);
        Assert.False(clocks.TransferPending);
        Assert.Equal(new[] { true, false }, levels.Skip(4));
    }

    [Theory]
    [InlineData(0x00, 2)]
    [InlineData(0x40, 4)]
    [InlineData(0x80, 8)]
    public void SystemClockUsesTheSelectedDivider(byte control, int expectedFalls)
    {
        var clocks = new Aic010Clocks();
        clocks.WriteControl(control);
        Assert.Equal(expectedFalls, CountFalls(clocks, false, 16));
    }

    [Theory]
    [InlineData(0x00, 2)]
    [InlineData(0x10, 4)]
    public void ReferenceProducesTwoOrFourCyclesPerByte(byte control, int expectedFalls)
    {
        var clocks = new Aic010Clocks();
        clocks.WriteControl(control);
        clocks.SelectReference(true);
        Assert.Equal(expectedFalls, CountFalls(clocks, true, 16));
    }

    [Theory]
    [InlineData(0x00, false, 4)]
    [InlineData(0x40, false, 2)]
    [InlineData(0x80, false, 1)]
    [InlineData(0x00, true, 4)]
    [InlineData(0x10, true, 2)]
    public void RequestStartsBeforeTheFallingEdgeAndEndsAfterIt(byte control, bool reference, int divider)
    {
        var clocks = new Aic010Clocks();
        clocks.WriteControl(control);
        clocks.SelectReference(reference);
        Assert.True(clocks.TryRequestTransfer());
        Assert.False(clocks.TryRequestTransfer());
        Advance(clocks, reference, divider - 1);
        // With the direct divider, the pulse begins at the first advancement from phase zero.
        if (divider == 1) Advance(clocks, reference, 1);
        else
        {
            Assert.True(clocks.ClockA);
            Assert.False(clocks.ClockB);
            Advance(clocks, reference, 1);
        }
        Assert.False(clocks.ClockA);
        Assert.False(clocks.ClockB);
        Advance(clocks, reference, 1);
        Assert.True(clocks.ClockB);
        Assert.False(clocks.TransferPending);
        Assert.True(clocks.TryRequestTransfer());
        Advance(clocks, reference, divider * 4);
        Assert.False(clocks.TransferPending);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GroupedAdvancementMatchesIndividualSourceEdges(bool reference)
    {
        for (var count = 0; count < 256; count++)
        {
            var grouped = new Aic010Clocks();
            var serial = new Aic010Clocks();
            grouped.SelectReference(reference);
            serial.SelectReference(reference);
            grouped.TryRequestTransfer();
            serial.TryRequestTransfer();
            Advance(grouped, reference, count);
            for (var tick = 0; tick < count; tick++) Advance(serial, reference, 1);
            Assert.Equal(serial.ClockA, grouped.ClockA);
            Assert.Equal(serial.ClockB, grouped.ClockB);
            Assert.Equal(serial.TransferPending, grouped.TransferPending);
        }
    }

    [Fact]
    public void DisabledAndUndefinedOutputsDoNotInventStableLevels()
    {
        var clocks = new Aic010Clocks();
        clocks.WriteControl(0x08);
        Assert.False(clocks.OutputsEnabled);
        Assert.Null(clocks.ClockA);
        Assert.Null(clocks.ClockB);
        clocks.AdvanceSystemHalfCycles(4);
        clocks.WriteControl(0);
        Assert.False(clocks.ClockA);
        clocks.WriteControl(0xc0);
        Assert.True(clocks.OutputsEnabled);
        Assert.False(clocks.SourceIsDefined);
        Assert.Null(clocks.ClockA);
        clocks.SelectReference(true);
        Assert.True(clocks.SourceIsDefined);
        Assert.NotNull(clocks.ClockA);
    }

    [Fact]
    public void InactiveSourceAndPhaseResetPreserveTheirOwnControl()
    {
        var clocks = new Aic010Clocks();
        clocks.WriteControl(0x07);
        clocks.TryRequestTransfer();
        clocks.AdvanceReferenceHalfCycles(4);
        Assert.True(clocks.ClockA);
        Assert.True(clocks.TransferPending);
        clocks.SelectReference(true);
        Assert.False(clocks.ClockA);
        clocks.ResetPhase();
        Assert.Equal(0x07, clocks.Control);
        Assert.True(clocks.ClockA);
        Assert.True(clocks.ClockB);
        Assert.False(clocks.TransferPending);
        Assert.Throws<ArgumentOutOfRangeException>(() => clocks.AdvanceSystemHalfCycles(-1));
    }

    private static int CountFalls(Aic010Clocks clocks, bool reference, int halves)
    {
        var count = 0;
        for (var tick = 0; tick < halves; tick++)
        {
            var before = clocks.ClockA;
            Advance(clocks, reference, 1);
            if (before == true && clocks.ClockA == false) count++;
        }
        return count;
    }

    private static void Advance(Aic010Clocks clocks, bool reference, int count)
    {
        if (reference) clocks.AdvanceReferenceHalfCycles(count);
        else clocks.AdvanceSystemHalfCycles(count);
    }
}
