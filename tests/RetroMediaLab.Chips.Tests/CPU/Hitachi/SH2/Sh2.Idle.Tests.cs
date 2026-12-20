using RetroMediaLab.Chips.CPU.Hitachi.SH2;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH2;

public sealed class Sh2IdleTests
{
    [Theory]
    [InlineData(0x8902, true, false)]
    [InlineData(0x8B02, false, false)]
    [InlineData(0x8D02, true, true)]
    [InlineData(0x8F02, false, true)]
    public void TakenBranchesMatchNormalInterpreter(int opcode, bool t, bool delayed)
    {
        var (idle, idleBus) = Create(false, (ushort)opcode);
        var (normal, normalBus) = Create(true, (ushort)opcode);
        idle.State.SR.T = normal.State.SR.T = t ? 1u : 0u;
        idle.Execute(idleBus, 1);
        normal.Execute(normalBus, 1);
        Assert.Equal(0x108u, idle.State.PC);
        Assert.Equal(2u, idle.State.Cycles);
        Assert.Equal(delayed ? 7u : 0u, idle.State.R[1]);
        Assert.Equal(normal.State.PC, idle.State.PC);
        Assert.Equal(normal.State.Cycles, idle.State.Cycles);
        Assert.Equal(normal.State.R, idle.State.R);
    }

    [Theory]
    [InlineData(0x8D02, false, 1)]
    [InlineData(0x8D02, false, 2)]
    [InlineData(0x8F02, true, 1)]
    [InlineData(0x8F02, true, 2)]
    public void UntakenDelayedBranchExecutesItsSlotOnceAcrossBudgets(int opcode, bool t, int budget)
    {
        var (idle, idleBus) = Create(false, (ushort)opcode, 0x7101);
        var (normal, normalBus) = Create(true, (ushort)opcode, 0x7101);
        idle.State.SR.T = normal.State.SR.T = t ? 1u : 0u;
        idle.Execute(idleBus, (uint)budget);
        normal.Execute(normalBus, (uint)budget);
        Assert.Equal(budget == 1 ? 0x102u : 0x104u, idle.State.PC);
        Assert.Equal(budget == 1 ? 0u : 1u, idle.State.R[1]);
        Assert.Equal(normal.State.PC, idle.State.PC);
        Assert.Equal(normal.State.Cycles, idle.State.Cycles);
        Assert.Equal(normal.State.R, idle.State.R);
        if (budget == 1)
        {
            idle.Execute(idleBus, 1);
            normal.Execute(normalBus, 1);
            Assert.Equal(0x104u, idle.State.PC);
            Assert.Equal(1u, idle.State.R[1]);
            Assert.Equal(normal.State.PC, idle.State.PC);
            Assert.Equal(normal.State.R, idle.State.R);
        }
    }

    private static (Sh2Core, Sh2Bus) Create(bool bypassIdle, ushort opcode, ushort slot = 0xE107)
    {
        ushort[] words = [opcode, slot, 0x0009, 0x0009, 0x2202];
        Sh2Core core = new(bypassIdle, false);
        Sh2Bus bus = new(core, static (_, _) => { });
        bus.Initialize(new RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2ExternalBusConnections(
            address => bus.ReadCacheRefill(address),
            (address, data, read, size) => bus.DmaAccess(address, data, read, size)), static (_, _) => false);
        bus.InstructionFetchList = Enumerable.Repeat<Func<Sh2Bus, uint, ushort>>(
            (_, address) => words[(address - 0x100) / 2], 256).ToArray();
        core.State.PC = 0x100;
        return (core, bus);
    }
}
