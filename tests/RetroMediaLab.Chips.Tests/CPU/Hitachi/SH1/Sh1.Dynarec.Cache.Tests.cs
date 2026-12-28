using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH1;

public sealed class Sh1DynarecCacheTests
{
    internal sealed class Serial : ISerialDevice
    {
        public int GetSerialBit() => 1;
        public void SetSerialBit(int bit) { }
    }

    internal static Sh1Bus Connect(Sh1Core cpu, Func<uint, ushort> fetch, Action<int> dma)
    {
        var device = new Sh1BusConnections(
            _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException(),
            _ => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(),
            (_, _) => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(),
            dma, (_, _) => { });
        return new Sh1Bus(cpu, (_, _) => { }, device) { InstructionFetchList = [fetch] };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BranchUsesLivePcAndFetchesEachSlotOnceBeforeDma(bool native)
    {
        using var cpu = new Sh1Core(false, false) { UseDynarec = native };
        cpu.Reset();
        var serial = new Serial();
        var events = new List<int>();
        ushort slot = 0xe007;
        var bus = Connect(cpu, address =>
        {
            events.Add((int)address);
            return (address & 2) == 0 ? (ushort)0xa001 : slot;
        }, cycles => events.Add(-cycles));
        foreach (uint pc in new uint[] { 0x100, 0x420, 0x100 })
        {
            events.Clear();
            cpu.State.PC = pc;
            cpu.ExecuteSh1(bus, 3, serial);
            Assert.Equal(new[] { (int)pc, (int)pc + 2, -3 }, events);
            Assert.Equal(pc + 6, cpu.State.PC);
            Assert.Equal((uint)(byte)slot, cpu.State.R[0]);
            Assert.Equal(0u, cpu.State.Cycles);
            slot++;
        }
    }
}
