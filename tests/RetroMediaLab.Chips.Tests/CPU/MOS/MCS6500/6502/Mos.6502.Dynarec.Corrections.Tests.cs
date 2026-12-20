using System.Reflection;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C12.Services;
using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Tests.CPU.MOS.MCS6500.Chip6502;

public sealed class DynarecCorrectionsTests
{
    public static IEnumerable<object[]> Cases =>
        from cmos in new[] { false, true }
        from opcode in new[] { 0xad, 0x8d, 0xee, 0x20, 0xb1, 0xbd, 0x10 }
        from cycles in Enumerable.Range(1, 6)
        select new object[] { cmos, opcode, cycles };

    [Theory]
    [MemberData(nameof(Cases))]
    public void CompiledInstructionPhasesPreserveTransfersAtEveryCycleDeadline(bool cmos, int opcode, int cycles)
        => Compare(cmos, opcode, cycles, 0);

    [Theory]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    [InlineData(false, 3)]
    [InlineData(false, 4)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    [InlineData(true, 4)]
    public void InputChangesDuringFusedCyclesMatchTheInterpreter(bool cmos, int signal)
        => Compare(cmos, 0xee, 6, signal);

    public static IEnumerable<object[]> BlockCases =>
        from cmos in new[] { false, true }
        from cycles in Enumerable.Range(1, 24)
        select new object[] { cmos, cycles };

    [Theory]
    [MemberData(nameof(BlockCases))]
    public void MultipleInstructionsMatchTheInterpreterAtEveryDeadline(bool cmos, int cycles)
        => CompareBlock(cmos, cycles, false);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChangedOpcodeExecutesItsActualInstructionAfterNativeExit(bool cmos)
        => CompareBlock(cmos, 18, true);

    [Theory]
    [InlineData(false, 0xd0)]
    [InlineData(true, 0xd0)]
    [InlineData(false, 0xbd)]
    [InlineData(true, 0xbd)]
    public void ConditionalInstructionExitKeepsTheTwoNativeTerminalLinks(bool cmos, int opcode)
    {
        var bus = new Bus(opcode, 0);
        using Cpu6502 cpu = cmos ? new Cpu65C12(bus, 2_000_000) : new Cpu6502(bus, 2_000_000);
        cpu.Reset();
        cpu.UseDynarec = true;
        cpu.RunWhile(() => false);
        var frontend = (DynarecApi.IFrontend)Field<object>(cpu, "_portableFrontend");
        var capture = frontend.Capture(frontend.GetKey());
        Assert.NotNull(capture.Block);
        Assert.False(capture.Block!.Terminal.Condition.IsNone);
        Assert.Equal(DynarecApi.Exit.Dispatch, capture.Block.Terminal.Reason);
        Assert.DoesNotContain(capture.Block.Instructions, node => node.Op == DynarecApi.IrOp.ReadMemory);
    }

    public static IEnumerable<object[]> OpcodeCases =>
        from cmos in new[] { false, true }
        from opcode in Enumerable.Range(0, 256)
        select new object[] { cmos, opcode };

    [Theory]
    [MemberData(nameof(OpcodeCases))]
    public void CapturedOpcodeMatchesTheInterpreter(bool cmos, int opcode)
        => CompareBlock(cmos, 12, false, opcode);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void BlockWithoutResetWiringHandlesItsDynamicConnection(bool cmos, bool connectReset)
        => CompareBlock(cmos, 24, false, unwired: true, connectReset: connectReset);

    public static IEnumerable<object[]> DirectReadCases =>
        from opcode in new[] { 0xa9, 0x69, 0xe9, 0x09, 0x29, 0x49, 0xc9, 0xe0, 0xc0,
            0xa5, 0xad, 0xb5, 0xbd, 0xb9, 0xb6, 0xa1, 0xb1, 0x24, 0x2c, 0xea, 0x0a, 0x4a, 0x2a, 0x6a, 0xe8, 0xca, 0x58, 0x78 }
        from budget in new[] { 1, 2, 5, 12, 21 }
        select new object[] { opcode, budget };

    [Theory]
    [MemberData(nameof(DirectReadCases))]
    public void DirectReadBlocksPreserveAtomicInstructionsAndState(int opcode, int budget)
        => CompareDirectRead(opcode, budget, 0, false, false);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void DirectReadBlocksPreserveIrqAndNmiSampling(int signal)
        => CompareDirectRead(0x58, 35, signal, false, false);

    [Fact]
    public void UnmappedDirectReadResumesAtTheOriginalInstruction()
        => CompareDirectRead(0xad, 18, 0, true, false);

    [Fact]
    public void ChangedDirectOpcodeRetiresBeforeExecutingItsReplacement()
        => CompareDirectRead(0xa9, 18, 0, false, true);

    private static void CompareDirectRead(int opcode, int budget, int signal, bool unmapped, bool change)
    {
        var first = new DirectBus(opcode, signal, unmapped);
        var second = new DirectBus(opcode, signal, unmapped);
        using var interpreted = new Cpu6502(first, 2_000_000);
        using var compiled = new Cpu6502(second, 2_000_000);
        interpreted.Reset(); compiled.Reset();
        var registers = interpreted.CaptureState() with { X = 0xff, Y = 0xff };
        interpreted.RestoreState(registers);
        compiled.RestoreState(registers);
        compiled.UseDynarec = true;
        compiled.RunInstructionsWhile(() => false);
        var frontend = (DynarecApi.IFrontend)Field<object>(compiled, "_portableFrontend");
        var engine = Field<DynarecApi.ExecutionEngine>(frontend, "_engine");
        typeof(Cpu6502).GetField("_portableAtomicInstructions", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(compiled, true);
        var capture = frontend.Capture(frontend.GetKey());
        Assert.NotNull(capture.Block);
        Assert.Contains(capture.Block!.Accesses, access => access.Space == 2);
        Assert.All(capture.Block.Calls.Where(call => call.Helper == 13), call => Assert.Equal(DynarecApi.HelperStateEffects.None, call.StateEffects));
        Assert.DoesNotContain(capture.Block.Calls, call => call.Helper is 1 or 2);
        var memory = Field<DynarecApi.NativeMemoryKernel>(engine, "_memory");
        var identity = new DynarecApi.CodeIdentity(frontend.Contract, Native.Platform.Current,
            Field<DynarecApi.CodeOptions>(engine, "_options"), memory.Layouts, capture.Block);
        var cache = Field<Native.SharedCodeCache<DynarecApi.CodeIdentity>>(engine, "_code");
        Assert.True(Field<DynarecApi.BindingRegistry>(engine, "_bindings").Install(1, identity, cache.Acquire(identity), out var binding));
        if (change) first.Memory[0x200] = second.Memory[0x200] = 0xa2;
        long end = compiled.Cycles + budget;
        long entries = engine.GetDiagnostics().Entries;
        compiled.RunInstructionsWhile(() => compiled.Cycles < end);
        while (interpreted.Cycles < end) interpreted.Step();
        Assert.True(engine.GetDiagnostics().Entries > entries);
        Assert.Equal(interpreted.Cycles, compiled.Cycles);
        Assert.Equal(first.Memory, second.Memory);
        Assert.Equal(first.CompletedReadCycles, second.CompletedReadCycles);
        Assert.Equal(interpreted.CaptureState() with { ClockPhaseAdvanced = false },
            compiled.CaptureState() with { ClockPhaseAdvanced = false });
        if (unmapped || change) Assert.True(binding!.IsRetired);
    }

    private sealed class DirectBus : ICpuBus
    {
        public byte[] Memory { get; } = new byte[65536];
        private readonly int _signal;
        private readonly bool _unmapped;
        private int _ticks;
        public int CompletedReadCycles { get; private set; }
        public RetroMediaLab.Chips.CPU.Common.Contracts.CpuBusControlSignals ControlSignals
            => RetroMediaLab.Chips.CPU.Common.Contracts.CpuBusControlSignals.None;
        public bool SupportsDeferredReadCycles => true;
        public bool Irq => _signal == 1 && _ticks >= 10;
        public bool Nmi => _signal == 2 && _ticks >= 10;
        public DirectBus(int opcode, int signal, bool unmapped)
        {
            _signal = signal; _unmapped = unmapped;
            Array.Fill(Memory, (byte)0xea);
            Memory[0xfffc] = 0; Memory[0xfffd] = 2;
            Memory[0xfffe] = 0; Memory[0xffff] = 4;
            Memory[0xfffa] = 0; Memory[0xfffb] = 4;
            Memory[0x200] = (byte)opcode; Memory[0x201] = 0x40; Memory[0x202] = 0x30;
        }
        public bool TryReadCode(ushort address, out byte value) { value = Memory[address]; return true; }
        public bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physical)
        {
            physical = address;
            bytes = default;
            if (_unmapped && address == 0x3000) return false;
            bytes = Memory.AsMemory(address, 256); return true;
        }
        public void CompleteDirectReadCycle() => CompletedReadCycles++;
        public byte Read(ushort address) { CompleteDirectReadCycle(); return Memory[address]; }
        public void Write(ushort address, byte value) => Memory[address] = value;
        public void Tick() => _ticks++;
    }

    private static void CompareBlock(bool cmos, int cycles, bool changeOpcode, int? firstOpcode = null, bool unwired = false, bool connectReset = false)
    {
        var first = new Bus(0xea, 0);
        var second = new Bus(0xea, 0);
        byte[] program = [0xa9, 0x15, 0x69, 0x03, 0x85, 0x40, 0xa2, 0x02, 0xe8, 0x88, 0xea, 0xea];
        program.CopyTo(first.Memory, 0x200);
        program.CopyTo(second.Memory, 0x200);
        if (firstOpcode is int opcode)
            first.Memory[0x200] = second.Memory[0x200] = (byte)opcode;
        using Cpu6502 interpreted = cmos ? new Cpu65C12(first, 2_000_000) : new Cpu6502(first, 2_000_000);
        using Cpu6502 compiled = cmos ? new Cpu65C12(second, 2_000_000) : new Cpu6502(second, 2_000_000);
        interpreted.Reset(); compiled.Reset();
        if (unwired)
        {
            first.SignalsAttached = second.SignalsAttached = false;
            // Recreate with the intended initial wiring, before any native capture.
            var state = compiled.CaptureState() with { SamplesReset = false };
            compiled.RestoreState(state);
            interpreted.RestoreState(interpreted.CaptureState() with { SamplesReset = false });
        }
        if (connectReset)
        {
            first.OnTick = tick => { if (tick == 11) interpreted.SetReset(true); if (tick == 13) interpreted.SetReset(false); };
            second.OnTick = tick => { if (tick == 11) compiled.SetReset(true); if (tick == 13) compiled.SetReset(false); };
        }
        compiled.UseDynarec = true;
        compiled.RunWhile(() => false);
        var frontend = (DynarecApi.IFrontend)Field<object>(compiled, "_portableFrontend");
        var engine = Field<DynarecApi.ExecutionEngine>(frontend, "_engine");
        int transfers = second.Transfers.Count;
        var capture = frontend.Capture(frontend.GetKey());
        Assert.Equal(transfers, second.Transfers.Count);
        Assert.NotNull(capture.Block);
        Assert.DoesNotContain(capture.Block!.Instructions, node => node.Op == DynarecApi.IrOp.ReadMemory);
        Assert.True(capture.Block.Instructions.Count(node => node.Op == DynarecApi.IrOp.Checkpoint) >=
            (firstOpcode.HasValue ? 1 : 2));
        var memory = Field<DynarecApi.NativeMemoryKernel>(engine, "_memory");
        var identity = new DynarecApi.CodeIdentity(frontend.Contract, Native.Platform.Current,
            Field<DynarecApi.CodeOptions>(engine, "_options"), memory.Layouts, capture.Block);
        var cache = Field<Native.SharedCodeCache<DynarecApi.CodeIdentity>>(engine, "_code");
        var registry = Field<DynarecApi.BindingRegistry>(engine, "_bindings");
        Assert.True(registry.Install(1, identity, cache.Acquire(identity), out var binding));
        if (changeOpcode)
        {
            first.Memory[0x200] = second.Memory[0x200] = 0xa2; // LDX replaces LDA; operand is unchanged.
        }
        long stop = compiled.Cycles + cycles;
        long entries = engine.GetDiagnostics().Entries;
        compiled.RunWhile(() => compiled.Cycles < stop);
        while (interpreted.Cycles < stop) interpreted.Clock();
        Assert.True(engine.GetDiagnostics().Entries > entries);
        Assert.Equal(stop, compiled.Cycles);
        Assert.Equal(first.Transfers, second.Transfers);
        Assert.Equal(first.Memory, second.Memory);
        Assert.Equal(interpreted.CaptureState() with { ClockPhaseAdvanced = false },
            compiled.CaptureState() with { ClockPhaseAdvanced = false });
        if (changeOpcode) Assert.True(binding!.IsRetired);
    }

    private static void Compare(bool cmos, int opcode, int cycles, int signal)
    {
        var first = new Bus(opcode, signal);
        var second = new Bus(opcode, signal);
        using Cpu6502 interpreted = cmos ? new Cpu65C12(first, 2_000_000) : new Cpu6502(first, 2_000_000);
        using Cpu6502 compiled = cmos ? new Cpu65C12(second, 2_000_000) : new Cpu6502(second, 2_000_000);
        interpreted.Reset(); compiled.Reset();
        interpreted.Clock(); compiled.Clock(); // opcode fetched normally on both CPUs
        compiled.UseDynarec = true;
        compiled.RunWhile(() => false);
        var frontend = (DynarecApi.IFrontend)Field<object>(compiled, "_portableFrontend");
        var engine = Field<DynarecApi.ExecutionEngine>(frontend, "_engine");
        var key = frontend.GetKey();
        var capture = frontend.Capture(key);
        Assert.NotNull(capture.Block);
        var memory = Field<DynarecApi.NativeMemoryKernel>(engine, "_memory");
        var identity = new DynarecApi.CodeIdentity(frontend.Contract, Native.Platform.Current,
            Field<DynarecApi.CodeOptions>(engine, "_options"), memory.Layouts, capture.Block!);
        var cache = Field<Native.SharedCodeCache<DynarecApi.CodeIdentity>>(engine, "_code");
        Assert.True(Field<DynarecApi.BindingRegistry>(engine, "_bindings").Install(1, identity, cache.Acquire(identity), out _));
        long stop = compiled.Cycles + cycles;
        long entries = engine.GetDiagnostics().Entries;
        compiled.RunWhile(() => compiled.Cycles < stop);
        while (interpreted.Cycles < stop) interpreted.Clock();
        Assert.True(engine.GetDiagnostics().Entries > entries);
        Assert.Equal(stop, compiled.Cycles);
        Assert.Equal(first.Transfers, second.Transfers);
        Assert.Equal(first.Memory, second.Memory);
        // ClockPhaseAdvanced is a driver marker: RunWhile finishes the clock,
        // Clock leaves this marker set. It is not a guest register or bus event.
        Assert.Equal(interpreted.CaptureState() with { ClockPhaseAdvanced = false },
            compiled.CaptureState() with { ClockPhaseAdvanced = false });
    }

    private static T Field<T>(object instance, string name)
    {
        for (Type? type = instance.GetType(); type is not null; type = type.BaseType)
            if (type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) is { } field)
                return (T)field.GetValue(instance)!;
        throw new MissingFieldException(name);
    }

    private sealed class Bus : ICpuBus
    {
        public byte[] Memory { get; } = new byte[65536];
        public List<(bool Write, ushort Address, byte Value)> Transfers { get; } = [];
        public bool SignalsAttached { get; set; } = true;
        public RetroMediaLab.Chips.CPU.Common.Contracts.CpuBusControlSignals ControlSignals => SignalsAttached
            ? RetroMediaLab.Chips.CPU.Common.Contracts.CpuBusControlSignals.All
            : RetroMediaLab.Chips.CPU.Common.Contracts.CpuBusControlSignals.None;
        public Action<int>? OnTick { get; set; }
        private int _ticks;
        private readonly int _signal;
        public bool Irq => _signal == 1 && _ticks >= 10;
        public bool Nmi => _signal == 2 && _ticks >= 10;
        public bool Ready => _signal != 3 || _ticks is < 10 or > 11;
        public bool ResetRequested => _signal == 4 && _ticks is >= 10 and <= 11;
        public Bus(int opcode, int signal)

        {
            _signal = signal;
            Array.Fill(Memory, (byte)0xea);
            Memory[0xfffc] = 0; Memory[0xfffd] = 2;
            Memory[0x200] = (byte)opcode; Memory[0x201] = 0xff; Memory[0x202] = 0x20;
        }
        public bool TryReadCode(ushort address, out byte value)
        {
            value = Memory[address];
            return true;
        }
        public byte Read(ushort address)
        {
            byte value = Memory[address]; Transfers.Add((false, address, value)); return value;
        }
        public void Write(ushort address, byte value)
        {
            Transfers.Add((true, address, value)); Memory[address] = value;
        }
        public void Tick() { _ticks++; OnTick?.Invoke(_ticks); }
    }
}
