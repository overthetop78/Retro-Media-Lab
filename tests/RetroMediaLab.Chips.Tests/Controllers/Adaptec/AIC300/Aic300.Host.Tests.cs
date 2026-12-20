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

namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC300;

public sealed class Aic300HostTests
{
    [Fact]
    public void ReadCombinesOutputLatchesWithBorrowedInputsAndBusyReadback()
    {
        var controller = Create();
        controller.SetHostBusInputs(true, true);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, byte.MaxValue);
        Assert.Equal(0xfd, Read(controller));
        Assert.True(controller.HostArbitrationPending);
        Assert.True(controller.HostSelectOutput);
        Assert.True(controller.HostBusyOutput);
        Assert.True(controller.HostInputEnabled);
        Assert.True(controller.HostOutputEnabled);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, 0);
        Assert.Equal(Aic300HostConstants.HostSelectInput | Aic300HostConstants.HostBusyInput, Read(controller));
        Assert.False(controller.HostArbitrationPending);
        Assert.False(controller.HostSelectOutput);
        Assert.False(controller.HostBusyOutput);
        controller.SetHostBusInputs(false, false);
        Assert.Equal(0, Read(controller));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ArbitrationWaitsForBothInputsThenForTheFullDelay(bool select, bool busy)
    {
        var controller = Create();
        controller.SetHostBusInputs(select, busy);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostArbitrate);
        controller.AdvanceHostInterfaceNanoseconds(uint.MaxValue);
        Assert.True(controller.HostArbitrationPending);
        Assert.False(controller.HostBusyOutput);
        Assert.Equal((select ? Aic300HostConstants.HostSelectInput : 0) | (busy ? Aic300HostConstants.HostBusyInput : 0), Read(controller));
        controller.SetHostBusInputs(false, false);
        controller.AdvanceHostInterfaceNanoseconds(99);
        Assert.True(controller.HostArbitrationPending);
        Assert.Equal(0, Read(controller));
        controller.AdvanceHostInterfaceNanoseconds(1);
        Assert.False(controller.HostArbitrationPending);
        Assert.Equal(Aic300HostConstants.HostBusyOutput | Aic300HostConstants.HostOutputEnable | Aic300HostConstants.HostArbitrate, Read(controller));
        Assert.True(controller.HostOutputEnabled);
        Assert.False(controller.HostSelectOutput);
    }

    [Fact]
    public void ActivityDuringTheDelayRequiresANewUninterruptedInterval()
    {
        var controller = Create();
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostArbitrate);
        controller.AdvanceHostInterfaceNanoseconds(99);
        controller.SetHostBusInputs(false, true);
        controller.AdvanceHostInterfaceNanoseconds(uint.MaxValue);
        controller.SetHostBusInputs(false, false);
        controller.AdvanceHostInterfaceNanoseconds(1);
        Assert.False(controller.HostBusyOutput);
        controller.AdvanceHostInterfaceNanoseconds(99);
        Assert.True(controller.HostBusyOutput);
    }

    [Fact]
    public void ReprogrammingCancelsThePendingArbitrationAndLargeDurationsDoNotOverflow()
    {
        var controller = Create();
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostArbitrate);
        controller.AdvanceHostInterfaceNanoseconds(99);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostSelectOutput);
        controller.AdvanceHostInterfaceNanoseconds(uint.MaxValue);
        Assert.Equal(Aic300HostConstants.HostSelectOutput, Read(controller));
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostArbitrate);
        controller.AdvanceHostInterfaceNanoseconds(0);
        Assert.False(controller.HostBusyOutput);
        controller.AdvanceHostInterfaceNanoseconds(uint.MaxValue);
        Assert.True(controller.HostBusyOutput);
    }

    [Fact]
    public void PointerResetPreservesControlButHeldResetClearsOutputsAndKeepsInputs()
    {
        var controller = Create();
        controller.SetHostBusInputs(true, true, true);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostSelectOutput | Aic300HostConstants.HostInputEnable | Aic300HostConstants.HostArbitrate);
        controller.TryWrite(Aic300RegisterConstants.ResetControl, 0);
        Assert.True(controller.HostSelectOutput);
        Assert.True(controller.HostInputEnabled);
        Assert.True(controller.HostArbitrationPending);
        controller.TryWrite(Aic300RegisterConstants.ResetControl, Aic300RegisterConstants.HoldReset);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, byte.MaxValue);
        controller.AdvanceHostInterfaceNanoseconds(uint.MaxValue);
        Assert.False(controller.HostSelectOutput);
        Assert.False(controller.HostBusyOutput);
        Assert.False(controller.HostInputEnabled);
        Assert.False(controller.HostOutputEnabled);
        Assert.False(controller.HostArbitrationPending);
        Assert.Equal(Aic300HostConstants.HostSelectInput | Aic300HostConstants.HostBusyInput, Read(controller));
        controller.TryWrite(Aic300RegisterConstants.ResetControl, 0);
        Assert.Equal(Aic300HostConstants.HostSelectInput | Aic300HostConstants.HostBusyInput, Read(controller));
    }

    [Fact]
    public void DmaOutputEnablesAfterRamReadAndReleasesOnAcknowledgeUnlessForced()
    {
        var controller = Create();
        controller.TryWrite(Aic300RegisterConstants.DmaControl, Aic300RegisterConstants.ReadPeripheral | Aic300RegisterConstants.ReadLatch);
        Assert.False(controller.HostOutputEnabled);
        Assert.True(controller.TryBeginHostRead(out _));
        Assert.True(controller.HostOutputEnabled);
        controller.SetHostBusInputs(false, false, true);
        Assert.False(controller.HostOutputEnabled);
        controller.SetHostBusInputs(false, false, false);
        Assert.False(controller.HostOutputEnabled);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostOutputEnable);
        Assert.True(controller.HostOutputEnabled);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, 0);
        controller.CompleteHostAcknowledgement();
        controller.SetHostBusInputs(false, false);
        Assert.False(controller.HostOutputEnabled);
    }

    [Fact]
    public void ManualInputEnableSurvivesTheEndOfDmaUntilExplicitlyCleared()
    {
        var controller = Create();
        controller.TryWrite(Aic300RegisterConstants.DmaControl, Aic300RegisterConstants.WriteLatch);
        Assert.True(controller.HostInputEnabled);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, Aic300HostConstants.HostInputEnable);
        Assert.True(controller.TryBeginHostWrite(0xa5));
        controller.CompleteHostAcknowledgement();
        Assert.True(controller.HostInputEnabled);
        controller.TryWrite(Aic300RegisterConstants.HostInterfaceControl, 0);
        Assert.False(controller.HostInputEnabled);
    }

    private static Aic300 Create()
    {
        var controller = new Aic300(new byte[1024]);
        Assert.True(controller.TryWrite(Aic300RegisterConstants.ResetControl, 0));
        return controller;
    }

    private static byte Read(Aic300 controller)
    {
        Assert.True(controller.TryRead(Aic300RegisterConstants.HostInterfaceControl, out var value));
        return value;
    }
}
