using RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi;

public sealed class Sh2BranchTimingTests
{
    // Renesas SH-1/SH-2/SH-DSP Software Manual, BF, BT, BF/S, BT/S and DT.
    [Theory]
    [InlineData(false, 0x8B01, 0, 3)]
    [InlineData(true,  0x8B01, 0, 3)]
    [InlineData(false, 0x8901, 1, 3)]
    [InlineData(true,  0x8901, 1, 3)]
    [InlineData(false, 0x8B01, 1, 1)]
    [InlineData(true,  0x8B01, 1, 1)]
    [InlineData(false, 0x8901, 0, 1)]
    [InlineData(true,  0x8901, 0, 1)]
    [InlineData(false, 0x8F01, 0, 2)]
    [InlineData(true,  0x8F01, 0, 2)]
    [InlineData(false, 0x8D01, 1, 2)]
    [InlineData(true,  0x8D01, 1, 2)]
    public void ConditionalBranchUsesItsOwnLatency(bool native, ushort opcode, uint t, int expected)
    {
        var bus = new Bus(opcode, 0x0009, 0);
        using var cpu = new Sh2<Bus>(bus) { UseDynarec = native, ProgramCounter = 0, StatusRegister = t };
        Assert.Equal(expected, cpu.Execute(1));
        Assert.Equal((ulong)expected, cpu.Cycles);
        Assert.Equal(expected == 3 ? 6u : 2u, cpu.ProgramCounter);
        if (expected == 2)
        {
            Assert.Equal(1, cpu.Execute(1));
            Assert.Equal(6u, cpu.ProgramCounter);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DecrementLoopIncludesTheLastUntakenBranch(bool native, bool accelerate)
    {
        foreach (int waits in new[] { 0, 2 })
        {
            var bus = new Bus(0x4310, 0x8BFD, waits);
            using var cpu = new Sh2<Bus>(bus) { UseDynarec = native, ProgramCounter = 0, AccelerateIdleLoops = accelerate };
            cpu.R[3] = 37;
            int clocks = 36 * (1 + 3 + 2 * waits) + 1 + 1 + 2 * waits;
            Assert.Equal(clocks, cpu.Execute(clocks));
            Assert.Equal(4u, cpu.ProgramCounter);
            Assert.Equal(0u, cpu.R[3]);
            Assert.Equal(1u, cpu.StatusRegister & 1);
            Assert.Equal(clocks, bus.Clock);
        }
    }

    // SH-1/SH-2/SH-DSP Software Manual, section 5. No pipeline contention.
    [Theory]
    [InlineData(0x002B, 4)] // RTE
    [InlineData(0x4007, 3)] // LDC.L
    [InlineData(0x4013, 2)] // STC.L
    [InlineData(0x401B, 4)] // TAS.B
    [InlineData(0xCC08, 3)] // TST.B
    [InlineData(0xCD08, 3)] // AND.B
    [InlineData(0xCE08, 3)] // XOR.B
    [InlineData(0xCF08, 3)] // OR.B
    [InlineData(0x0017, 2)] // MUL.L
    [InlineData(0x3015, 2)] // DMULU.L
    [InlineData(0x301D, 2)] // DMULS.L
    [InlineData(0x001F, 3)] // MAC.L
    [InlineData(0x401F, 3)] // MAC.W
    public void InstructionClocksExcludeBusWaits(ushort opcode, int expected)
    {
        foreach (bool native in new[] { false, true })
        {
            var bus = new Bus(opcode, 0x0009, 0);
            using var cpu = new Sh2<Bus>(bus) { UseDynarec = native, ProgramCounter = 0 };
            cpu.R[0] = cpu.R[1] = cpu.R[15] = 0x100;
            Assert.Equal(expected, cpu.Execute(1));
            Assert.Equal(expected, bus.Clock);
        }
    }

    private sealed class Bus(ushort first, ushort second, int waits) : ISh2Bus
    {
        public int Clock { get; private set; }
        public void AdvanceCycles(int cycles) => Clock += cycles;
        public int WaitStates(uint address, bool write) => waits;
        public ushort Read16(uint address) => address switch { 0 => first, 2 => second, _ => 0x0009 };
        public byte Read8(uint address) => address >= 0xFC ? (byte)0 : throw new InvalidOperationException();
        public uint Read32(uint address) => address >= 0xFC ? (byte)0 : throw new InvalidOperationException();
        public void Write8(uint address, byte value) => Assert.True(address >= 0xFC);
        public void Write16(uint address, ushort value) => throw new InvalidOperationException();
        public void Write32(uint address, uint value) => Assert.True(address >= 0xFC);
    }
}
