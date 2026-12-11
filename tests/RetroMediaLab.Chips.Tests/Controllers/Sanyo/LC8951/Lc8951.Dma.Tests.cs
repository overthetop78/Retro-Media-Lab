using System.Reflection;
using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Tests.Shared.Controllers;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951DmaTests
{
    [Fact]
    public void FutureDeadlinePartialTransferAndTerminationPreserveHardwareState()
    {
        var bus = new MegaCdChipBus();
        var chip = new Lc8951(bus);
        chip.Initialize();
        chip.Reset();
        object state = typeof(Lc8951).GetField("cdc", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(chip)!;
        state.GetType().GetField("dbc")!.SetValue(state, (Register16)(ushort)15);
        state.GetType().GetField("ifctrl")!.SetValue(state, (byte)0x40);
        bus.Registers[0x32 >> 1].Low = 0x20;
        bus.SubStopped = 0x10;
        chip.CycleCounters[0] = 1000;
        chip.ActiveDma = chip.ProgramDmaCallback;
        chip.UpdateDma(900);
        chip.UpdateDma(1000);
        chip.UpdateDma(1112);
        Assert.Empty(bus.Transfers);
        chip.UpdateDma(1113);
        Assert.Equal(new uint[] { 8 }, bus.Transfers);
        Assert.Equal(1128, chip.CycleCounters[0]);
        byte[] context = new byte[Lc8951.ContextSize];
        Assert.Equal(context.Length, chip.SaveContext(context));
        chip.UpdateDma(1120);
        Assert.Single(bus.Transfers);
        chip.UpdateDma(1241);
        Assert.Equal(new uint[] { 8, 8 }, bus.Transfers);
        Assert.Equal(1256, chip.CycleCounters[0]);
        Assert.Null(chip.ActiveDma);
        Assert.Null(chip.HaltedDma);
        Assert.Equal(0x20, bus.PendingInterrupts);
        Assert.Equal(0x80, bus.Registers[0x04 >> 1].High);
        Assert.Equal(0u, bus.SubStopped);
        Assert.Equal(1256, bus.SubCycles);
        Assert.Single(bus.Interrupts);
        Assert.Equal(context.Length, chip.LoadContext(context));
        byte[] restored = new byte[context.Length];
        chip.SaveContext(restored);
        Assert.Equal(context, restored);
        chip.UpdateDma(1241);
        Assert.Equal(8u, bus.Transfers[^1]);
    }

    [Fact]
    public void SignedElapsedSupportsCounterWrap()
    {
        var bus = new MegaCdChipBus();
        var chip = new Lc8951(bus);
        chip.Initialize();
        chip.Reset();
        object state = typeof(Lc8951).GetField("cdc", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(chip)!;
        state.GetType().GetField("dbc")!.SetValue(state, (Register16)(ushort)31);
        chip.ActiveDma = chip.ProgramDmaCallback;
        chip.CycleCounters[0] = -16;
        chip.UpdateDma(0xffffffe0);
        Assert.Empty(bus.Transfers);
        chip.UpdateDma(112);
        Assert.Equal(new uint[] { 8 }, bus.Transfers);
        Assert.Equal(112, chip.CycleCounters[0]);
    }
}
