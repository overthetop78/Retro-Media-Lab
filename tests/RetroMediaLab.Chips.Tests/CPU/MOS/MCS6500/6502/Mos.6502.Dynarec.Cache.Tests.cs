using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C12.Services;

namespace RetroMediaLab.Chips.Tests.CPU.MOS.MCS6500.Chip6502;

public sealed class Mos6502DynarecCacheTests
{
    internal sealed class Bus : ICpuBus
    {
        internal readonly byte[] Ram = new byte[65536];

        internal Bus()
        {
            Array.Fill(Ram, (byte)0xea);
            Ram[0xfffc] = 0;
            Ram[0xfffd] = 2;
        }

        public CpuBusControlSignals ControlSignals { get; init; } = CpuBusControlSignals.All;
        public int DirectCycles { get; private set; }
        public void CompleteDirectReadCycle() => DirectCycles++;
        public bool SupportsDeferredReadCycles { get; init; }
        public bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
        {
            physicalAddress = address;
            bytes = Ram.AsMemory(address, 256);
            return SupportsDeferredReadCycles;
        }

        public bool Irq => false;
        public bool Nmi { get; set; }
        public byte Read(ushort address) => Ram[address];
        internal Action<ushort, byte>? Writing { get; set; }
        public void Write(ushort address, byte value)
        {
            Writing?.Invoke(address, value);
            Ram[address] = value;
        }
        public void Tick() { }
        public bool TryReadCode(ushort address, out byte value)
        {
            value = Ram[address];
            return true;
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RewrittenRamRunsAfterResetOrRestore(bool cmos, bool restore)
    {
        var bus = new Bus();
        using Cpu6502 cpu = cmos ? new Cpu65C12(bus, 2_000_000) : new Cpu6502(bus, 2_000_000);
        cpu.Reset();
        var initial = cpu.CaptureState();
        cpu.UseDynarec = true;
        bus.Ram[0x200] = 0xa9; // LDA #$3a
        bus.Ram[0x201] = 0x3a;
        cpu.RunClockCyclesUntil(cpu.Cycles + 2);
        Assert.Equal(0x3a, cpu.A);
        Assert.Equal(0x202, cpu.PC);

        bus.Ram[0x200] = 0xa2; // LDX #$47
        bus.Ram[0x201] = 0x47;
        if (restore) cpu.RestoreState(initial);
        else cpu.Reset();
        byte accumulator = cpu.A;
        cpu.RunClockCyclesUntil(cpu.Cycles + 2);
        Assert.Equal(accumulator, cpu.A);
        Assert.Equal(0x47, cpu.X);
        Assert.Equal(0x202, cpu.PC);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AtomicSliceObservesChangedCodeWithoutReset(bool direct)
    {
        var first = new Bus();
        var second = new Bus { SupportsDeferredReadCycles = direct };
        // LDA #$31, STA $26, JMP $0200
        byte[] code = [0xa9,0x31, 0x85,0x26, 0x4c,0x00,0x02];
        code.CopyTo(first.Ram, 0x200);
        code.CopyTo(second.Ram, 0x200);
        using var reference = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        reference.Reset();
        compiled.Reset();
        compiled.UseDynarec = true;
        long start = reference.Cycles;
        foreach (int budget in new[] { 1, 4, 8, 10, 15, 23 })
        {
            if (budget == 10)
            {
                first.Ram[0x200] = second.Ram[0x200] = 0xa2; // LDX #$72
                first.Ram[0x201] = second.Ram[0x201] = 0x72;
            }
            while (reference.Cycles < start + budget) reference.Step();
            compiled.RunInstructionsWhile(() => compiled.Cycles < start + budget);
            Assert.True(compiled.AtInstructionBoundary);
            Assert.Equal((reference.PC, reference.Cycles, reference.A, reference.X, reference.P),
                (compiled.PC, compiled.Cycles, compiled.A, compiled.X, compiled.P));
            Assert.Equal(first.Ram, second.Ram);
        }
        Assert.Equal(0x72, compiled.X);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(9)]
    public void DirectWritesExposeTheSameBusStateAcrossResumes(int stop)
    {
        var first = new Bus { ControlSignals = CpuBusControlSignals.None };
        var second = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        // LDA #$7f, STA $20, INC $20, PHA, JSR $020e, PLA, STA $21, NOP, ASL $20, RTS
        byte[] code = [0xa9, 0x7f, 0x85, 0x20, 0xe6, 0x20, 0x48, 0x20, 0x0e, 0x02, 0x68, 0x85, 0x21, 0xea, 0x06, 0x20, 0x60];
        code.CopyTo(first.Ram, 0x200);
        code.CopyTo(second.Ram, 0x200);
        using var reference = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        reference.Reset();
        compiled.Reset();
        compiled.UseDynarec = true;
        static (long, ushort, byte, byte, byte, byte, byte) State(Cpu6502 cpu)
            => (cpu.Cycles, cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
        var expected = new List<(ushort, byte, long, ushort, byte, byte)>();
        var actual = new List<(ushort, byte, long, ushort, byte, byte)>();
        first.Writing = (a, v) => expected.Add((a, v, reference.Cycles, reference.PC, reference.A, reference.S));
        second.Writing = (a, v) => actual.Add((a, v, compiled.Cycles, compiled.PC, compiled.A, compiled.S));
        int step = 0;
        foreach (int limit in new[] { stop, 10 })
        {
            for (; step < limit; step++) reference.Step();
            compiled.RunInstructionsWhile(() => compiled.Cycles < reference.Cycles);
            Assert.Equal(expected, actual);
            Assert.Equal(State(reference), State(compiled));
            Assert.Equal(first.Ram, second.Ram);
        }
        Assert.True(second.DirectCycles > 0);
        Assert.Equal(0x7f, second.Ram[0x21]);
        Assert.Equal(0, second.Ram[0x20]);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(9)]
    public void DirectStackRestoresDecimalModeAtTheNextInstruction(int stop)
    {
        var first = new Bus { ControlSignals = CpuBusControlSignals.None };
        var second = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        // SED, CLC, LDA #$09, PHP, CLD, SEC, PLP, ADC #$01, STA $22, CLD, ADC #$09, STA $23
        byte[] code = [0xf8, 0x18, 0xa9, 0x09, 0x08, 0xd8, 0x38, 0x28, 0x69, 0x01, 0x85, 0x22, 0xd8, 0x69, 0x09, 0x85, 0x23];
        code.CopyTo(first.Ram, 0x200);
        code.CopyTo(second.Ram, 0x200);
        using var reference = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        reference.Reset();
        compiled.Reset();
        compiled.UseDynarec = true;
        int step = 0;
        foreach (int limit in new[] { stop, 12 })
        {
            for (; step < limit; step++) reference.Step();
            compiled.RunInstructionsWhile(() => compiled.Cycles < reference.Cycles);
            Assert.Equal((reference.Cycles, reference.PC, reference.P, reference.S, reference.A),
                (compiled.Cycles, compiled.PC, compiled.P, compiled.S, compiled.A));
            Assert.Equal(first.Ram, second.Ram);
        }
        Assert.True(second.DirectCycles > 0);
        Assert.Equal(0x10, second.Ram[0x22]);
        Assert.Equal(0x19, second.Ram[0x23]);
    }

    [Theory]
    [InlineData(0x0200)]
    [InlineData(0x0201)]
    [InlineData(0x02fc)]
    [InlineData(0x02fd)]
    [InlineData(0x02fe)]
    [InlineData(0x02ff)]
    [InlineData(0xffff)]
    public void DirectInstructionReadsCurrentOperandAcrossPagesAndAddressWrap(int pc)
    {
        var first = new Bus { ControlSignals = CpuBusControlSignals.None };
        var second = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        foreach (var bus in new[] { first, second })
        {
            bus.Ram[0xfffc] = (byte)pc;
            bus.Ram[0xfffd] = (byte)(pc >> 8);
            // LDA $4104, STA $4106, INC $4106, JMP pc
            byte[] code = [0xad, 4, 0x41, 0x8d, 6, 0x41, 0xee, 6, 0x41, 0x4c, (byte)pc, (byte)(pc >> 8)];
            for (int i = 0; i < code.Length; i++) bus.Ram[(pc + i) & 0xffff] = code[i];
            bus.Ram[0x4104] = 0x13;
            bus.Ram[0x4205] = 0x7f;
        }
        using var reference = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        reference.Reset();
        compiled.Reset();
        compiled.UseDynarec = true;
        foreach (int expected in new[] { 0x14, 0x80 })
        {
            long end = reference.Cycles + 17;
            while (reference.Cycles < end) reference.Step();
            compiled.RunInstructionsWhile(() => compiled.Cycles < end);
            Assert.Equal((reference.Cycles, reference.PC, reference.P, reference.A),
                (compiled.Cycles, compiled.PC, compiled.P, compiled.A));
            Assert.Equal(pc, compiled.PC);
            Assert.Equal(expected, second.Ram[0x4106]);
            Assert.Equal(first.Ram, second.Ram);
            first.Ram[(pc + 1) & 0xffff] = second.Ram[(pc + 1) & 0xffff] = 5;
            first.Ram[(pc + 2) & 0xffff] = second.Ram[(pc + 2) & 0xffff] = 0x42;
        }
        Assert.True(second.DirectCycles > 0);
    }

    [Fact]
    public void DirectJsrReadsTargetHighByteAfterStackWrites()
    {
        var bus = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        bus.Ram[0x200] = 0x20;
        bus.Ram[0x201] = 0x34;
        bus.Ram[0x202] = 0x12;
        int pushes = 0;
        bus.Writing = (_, _) =>
        {
            if (++pushes == 2) bus.Ram[0x202] = 0x56;
        };
        using var compiled = new Cpu6502(bus, 2_000_000);
        compiled.Reset();
        compiled.UseDynarec = true;
        long end = compiled.Cycles + 6;
        compiled.RunInstructionsWhile(() => compiled.Cycles < end);
        Assert.Equal(2, pushes);
        Assert.Equal(end, compiled.Cycles);
        Assert.Equal(0x5634, compiled.PC);
        Assert.True(bus.DirectCycles > 0);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void DirectReadRunStopsAtEachBoundary(int limit)
    {
        var first = new Bus { ControlSignals = CpuBusControlSignals.None };
        var second = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        foreach (var bus in new[] { first, second })
        {
            // LDA #$41, TAX, EOR $82, ASL A, INX, STA $12
            byte[] code = [0xa9, 0x41, 0xaa, 0x45, 0x82, 0x0a, 0xe8, 0x85, 0x12];
            code.CopyTo(bus.Ram, 0x200);
            bus.Ram[0x82] = 0x17;
            bus.Ram[0xfffa] = 0;
            bus.Ram[0xfffb] = 4;
        }
        using var reference = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        reference.Reset();
        compiled.Reset();
        compiled.UseDynarec = true;
        long start = reference.Cycles;
        while (reference.Cycles < start + limit) reference.Step();
        compiled.RunInstructionsWhile(() => compiled.Cycles < start + limit);
        Assert.Equal(limit, second.DirectCycles);
        for (int step = 0; step < 3; step++)
        {
            Assert.Equal((reference.Cycles, reference.PC, reference.P, reference.A, reference.X),
                (compiled.Cycles, compiled.PC, compiled.P, compiled.A, compiled.X));
            Assert.Equal(first.Ram, second.Ram);
            if (step == 2) break;
            first.Nmi = second.Nmi = true;
            reference.Step();
            compiled.RunInstructionsWhile(() => compiled.Cycles < reference.Cycles);
        }
        Assert.Equal(0x400, compiled.PC);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectReadRunUsesLiveCodeAndDataAtEachBoundary(bool changeOpcode)
    {
        var bus = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        byte[] code = [0xa9, 0x01, 0x49, 0x03, 0x45, 0x0f, 0xaa, 0x85, 0x12];
        code.CopyTo(bus.Ram, 0x200);
        using var cpu = new Cpu6502(bus, 2_000_000);
        cpu.Reset();
        cpu.UseDynarec = true;
        long start = cpu.Cycles;
        cpu.RunInstructionsWhile(() =>
        {
            long cycle = cpu.Cycles - start;
            if (cycle == 2) bus.Ram[0x203] = 0x56;
            if (cycle == 4)
            {
                if (changeOpcode) bus.Ram[0x204] = 0xa5;
                bus.Ram[0x205] = 0x82;
                bus.Ram[0x82] = 0x31;
            }
            if (cycle == 7) bus.Ram[0x82] = 0x22;
            return cycle < 12;
        });
        Assert.Equal(start + 12, cpu.Cycles);
        Assert.Equal(0x209, cpu.PC);
        Assert.Equal(changeOpcode ? 0x31 : 0x66, cpu.X);
        Assert.Equal(cpu.X, bus.Ram[0x12]);
    }

    [Fact]
    public void DirectReadRunPublishesItsPrefixOnCallbackFailure()
    {
        var bus = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        byte[] code = [0xa9, 0x41, 0xaa, 0xe8, 0xe8, 0x85, 0x10];
        code.CopyTo(bus.Ram, 0x200);
        using var cpu = new Cpu6502(bus, 2_000_000);
        cpu.Reset();
        cpu.UseDynarec = true;
        long start = cpu.Cycles;
        var failure = new OperationCanceledException();
        var error = Record.Exception(() => cpu.RunInstructionsWhile(() =>
            cpu.Cycles < start + 6 ? true : throw failure));
        Assert.NotNull(error);
        Assert.Same(failure, error.GetBaseException());
        Assert.Equal(start + 6, cpu.Cycles);
        Assert.Equal(0x204, cpu.PC);
        Assert.Equal(0x42, cpu.X);
        cpu.RunInstructionsWhile(() => cpu.Cycles < start + 8);
        Assert.Equal(0x43, cpu.X);
    }

    [Theory]
    [InlineData(0xa9)] // LDA #$02
    [InlineData(0xd0)] // BNE +2
    [InlineData(0x4c)] // JMP $0302
    [InlineData(0x85)] // STA $02
    [InlineData(0xe6)] // INC $02
    [InlineData(0x48)] // PHA
    public void AtomicStopAndNmiResumeAtTheSameBoundary(int opcode)
    {
        var first = new Bus { ControlSignals = CpuBusControlSignals.None };
        var second = new Bus { ControlSignals = CpuBusControlSignals.None, SupportsDeferredReadCycles = true };
        foreach (var bus in new[] { first, second })
        {
            bus.Ram[0x200] = (byte)opcode;
            bus.Ram[0x201] = 2;
            bus.Ram[0x202] = 3;
            bus.Ram[0xfffa] = 0;
            bus.Ram[0xfffb] = 4;
        }
        using var reference = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        reference.Reset();
        compiled.Reset();
        compiled.UseDynarec = true;
        first.Nmi = second.Nmi = true;
        for (int step = 0; step < 3; step++)
        {
            long start = reference.Cycles;
            reference.Step();
            compiled.RunInstructionsWhile(() => compiled.Cycles == start);
            Assert.True(compiled.AtInstructionBoundary);
            Assert.Equal((reference.PC, reference.Cycles, reference.A, reference.P, reference.S),
                (compiled.PC, compiled.Cycles, compiled.A, compiled.P, compiled.S));
            Assert.Equal(first.Ram, second.Ram);
            if (step == 0) Assert.True(second.DirectCycles > 0);
            if (step == 1) Assert.Equal(0x400, compiled.PC);
        }
    }
}
