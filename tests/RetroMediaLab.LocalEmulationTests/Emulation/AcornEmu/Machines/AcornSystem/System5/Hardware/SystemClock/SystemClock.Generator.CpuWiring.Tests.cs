using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Services;

namespace RetroMediaLab.Tests.Emulation.AcornHardware.AcornSystem;

public sealed class SystemClockCpuWiringTests
{
    [Fact]
    public void PhysicalClockAndWaitReadyCircuitSuspendAWriteAndReleaseTheExternalBus()
    {
        var (cpu, bus) = Start(0xa9, 0x5a, 0x8d, 0, 0x20, 0x4c, 5, 2);
        var source = new SystemClockGenerator();
        var control = new SystemCpuClockControl(2_000_000);
        long independentEdges = 0;
        try
        {
            bus.OnPreparation = control.SetCpuRead;
            control.ReadyChanged = high => { bus.BuffersEnabled = high; cpu.SetReady(high); };
            cpu.SetReady(control.Ready); bus.BuffersEnabled = control.BusBuffersEnabled;
            control.CpuClockChanged = cpu.SetPhaseZeroInput;
            cpu.SetPhaseZeroInput(control.CpuClockHigh);
            source.Clock2MHzChanged = control.SetSelectedClock;
            control.SetSelectedClock(source.Clock2MHz);
            source.Clock1MHzChanged = _ => independentEdges++;
            source.AdvanceClocks(60); // LDA and STA address prepared; write still pending.
            Assert.True(bus.Writing);
            Assert.Equal(0x2000, bus.Address);
            var beforeWrite = bus.Transfers.Count;
            var beforeCycles = cpu.Cycles;
            var beforeIndependent = independentEdges;
            control.SetMemoryReady(false);
            source.AdvanceClocks(240);
            Assert.True(cpu.PhaseTwoHigh);
            Assert.Equal(beforeWrite, bus.Transfers.Count);
            Assert.Equal(beforeCycles, cpu.Cycles);
            Assert.True(independentEdges > beforeIndependent);
            control.SetMemoryReady(true);
            source.AdvanceClocks(12);
            Assert.Equal(beforeWrite + 1, bus.Transfers.Count);
            Assert.Equal(0x5a, bus.Memory[0x2000]);
            source.AdvanceClocks(240);
            Assert.Single(bus.Transfers, t => t.Write && t.Address == 0x2000);

            beforeCycles = cpu.Cycles;
            var beforeGrant = bus.Transfers.Count;
            var pc = cpu.PC;
            control.SetBusRequest(false);
            source.AdvanceClocks(240);
            Assert.False(control.Ready); Assert.False(bus.BuffersEnabled);
            Assert.Equal(beforeGrant, bus.Transfers.Count);
            Assert.Equal(pc, cpu.PC);
            Assert.Equal(beforeCycles + 20, cpu.Cycles);
            control.SetBusRequest(true);
            source.AdvanceClocks(24);
            Assert.True(bus.BuffersEnabled);
            Assert.True(bus.Transfers.Count > beforeGrant);
        }
        finally
        {
            source.Clock2MHzChanged = null; source.Clock1MHzChanged = null;
            control.CpuClockChanged = null; control.ReadyChanged = null;
            bus.OnPreparation = null;
        }
    }

    private static (Cpu6502 Cpu, Bus Bus) Start(params byte[] program)
    {
        var bus = new Bus();
        program.CopyTo(bus.Memory, 0x200);
        var cpu = new Cpu6502(bus, 2_000_000);
        cpu.SetReset(false); cpu.SetReady(true); cpu.SetIrq(false); cpu.SetNmi(false); cpu.SetOverflowInput(false);
        cpu.Reset();
        bus.Transfers.Clear(); bus.Presentations = 0;
        return (cpu, bus);
    }

    private sealed class Bus : ICpuBus, ICpuBusCyclePins
    {
        public byte[] Memory { get; } = new byte[65536];
        public List<(bool Write, ushort Address, byte Data, bool Sync)> Transfers { get; } = [];
        public int Presentations;
        public ushort Address;
        public bool Writing;
        public byte Data;
        public bool Sync;
        public bool BuffersEnabled = true;
        public Action<bool>? OnPreparation;
        public bool Irq => false;
        public bool Nmi => false;
        public Bus()
        {
            Memory[0xfffd] = 2;
            Memory[0xfffb] = Memory[0xffff] = 3;
        }
        public void PrepareRead(ushort address) { Address = address; Writing = false; Presentations++; OnPreparation?.Invoke(true); }
        public void PrepareWrite(ushort address, byte value) { Address = address; Data = value; Writing = true; Presentations++; OnPreparation?.Invoke(false); }
        public byte Read(ushort address)
        {
            Assert.Equal(address, Address); Assert.False(Writing);
            if (!BuffersEnabled) return byte.MaxValue;
            var value = Memory[address]; Transfers.Add((false, address, value, Sync)); return value;
        }
        public void Write(ushort address, byte value)
        {
            Assert.Equal(address, Address); Assert.True(Writing); Assert.Equal(value, Data);
            Assert.True(BuffersEnabled);
            Memory[address] = value; Transfers.Add((true, address, value, Sync));
        }
        public void Tick() { }
        public void SetSync(bool asserted) => Sync = asserted;
    }
}
