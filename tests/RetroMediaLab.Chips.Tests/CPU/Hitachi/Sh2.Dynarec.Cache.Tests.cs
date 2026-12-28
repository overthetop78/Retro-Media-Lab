using RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using Cpu7095 = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi;

public sealed class Sh2DynarecCacheTests
{
    private sealed class WordDataBus : ISh2Bus, ISh2NativeMappedBus
    {
        internal const uint Start = 0x200000;
        internal readonly ushort[] Words = [0x81fe, 0x3456];
        internal readonly byte[] Data = new byte[4];
        internal readonly List<uint> Reads = [];
        internal readonly List<(uint Address, int Size, uint Value)> Writes = [];
        internal bool Writable;
        internal readonly byte[] Rom = new byte[4];
        internal ushort Instruction;
        internal WordDataBus() => Publish();
        internal void Publish() => System.Runtime.InteropServices.MemoryMarshal.AsBytes(Words.AsSpan()).CopyTo(Data);
        public Sh2NativeReadMap GetNativeReadMap() => new(default)
        {
            WordRegions = new Sh2WordReadRegion[]
            {
                Writable ? Sh2WordReadRegion.Ram(Start, Data) : new(Start, Data),
                new(Start * 2, Rom)
            }
        };
        public ushort Fetch16(uint address) => Instruction;
        public byte Read8(uint address) { Reads.Add(address); return 0xab; }
        public ushort Read16(uint address) { Reads.Add(address); return Instruction; }
        public uint Read32(uint address)
        {
            if (address < 8) return 0;
            Reads.Add(address);
            return 0x41424344;
        }
        public void Write8(uint address, byte value) => Writes.Add((address, sizeof(byte), value));
        public void Write16(uint address, ushort value) => Writes.Add((address, sizeof(ushort), value));
        public void Write32(uint address, uint value) => Writes.Add((address, sizeof(uint), value));
    }

    [Theory]
    [InlineData(0x2210, 0u, 1, 0xd4u, 0xd4fe, 0x3456)]
    [InlineData(0x2210, 1u, 1, 0xd4u, 0x81d4, 0x3456)]
    [InlineData(0x2211, 0u, 2, 0xc3d4u, 0xc3d4, 0x3456)]
    [InlineData(0x2212, 0u, 4, 0xa1b2c3d4u, 0xa1b2, 0xc3d4)]
    public void DirectStoresRespectAliasesPermissionsAndDeviceOrder(int instruction, uint offset,
        int size, uint deviceValue, int first, int second)
    {
        var bus = new WordDataBus { Instruction = (ushort)instruction, Writable = true };
        using var cpu = new Cpu7095(bus) { MemoryMode = Sh7095MemoryMode.DirectMapped, UseDynarec = true };
        void Write(uint address)
        {
            cpu.ProgramCounter = 0;
            cpu.WriteGeneralRegister(1, 0xa1b2c3d4);
            cpu.WriteGeneralRegister(2, address);
            Assert.Equal(1, cpu.Execute(1));
        }
        uint source = WordDataBus.Start + offset;
        foreach (uint alias in new uint[] { 0, 0x20000000 })
        {
            bus.Publish();
            Write(source + alias);
            Assert.Empty(bus.Writes);
            Assert.Equal((ushort)first, BitConverter.ToUInt16(bus.Data));
            Assert.Equal((ushort)second, BitConverter.ToUInt16(bus.Data, 2));
        }
        foreach (uint address in new[] { source + 4, source + WordDataBus.Start })
        {
            Write(address);
            Assert.Equal((address, size, deviceValue), Assert.Single(bus.Writes));
            bus.Writes.Clear();
        }
        Assert.Equal(new byte[4], bus.Rom);
        if (size == 4)
        {
            Write(source + 2);
            Assert.Equal((source + 2, size, deviceValue), Assert.Single(bus.Writes));
            bus.Writes.Clear();
        }
        cpu.MemoryMode = Sh7095MemoryMode.Cached;
        Write(source);
        Assert.Equal((source, size, deviceValue), Assert.Single(bus.Writes));
    }

    [Fact]
    public void StoreThroughLiveWordMapReplacesTheFollowingInstruction()
    {
        var bus = new WordBus(0x2211, 0x7301, 9, 9, 9, 9, 9, 9) { Writable = true };
        using var cpu = new Sh2<WordBus>(bus) { UseNativeMappedReads = true, UseDynarec = true };
        foreach (uint step in new uint[] { 1, 2, 3 })
        {
            cpu.ProgramCounter = 0;
            cpu.R[1] = 0x7300 + step;
            cpu.R[2] = 2;
            cpu.R[3] = 0;
            Assert.Equal(6, cpu.Execute(6));
            Assert.Equal(step, cpu.R[3]);
        }
        Assert.Equal(0, bus.WordStores);
    }

    [Theory]
    [InlineData(0x6010, 0xffc, 0xffffff81u, 0x12u)]
    [InlineData(0x6010, 0xfff, 0x56u, 0x78u)]
    [InlineData(0x6011, 0xffe, 0x3456u, 0x5678u)]
    [InlineData(0x6012, 0xffc, 0x81fe3456u, 0x12345678u)]
    public void DataArrayMirrorsReadLiveBigEndianBytesAcrossModes(int instruction, int offset,
        uint initial, uint next)
    {
        var bus = new WordDataBus { Instruction = (ushort)instruction };
        using var cpu = new Cpu7095(bus) { MemoryMode = Sh7095MemoryMode.DirectMapped, UseDynarec = true };
        void Check(uint mirror, uint expected)
        {
            cpu.ProgramCounter = 0;
            cpu[1] = mirror + (uint)offset;
            Assert.Equal(1, cpu.Execute(1));
            Assert.Equal(expected, cpu[0]);
        }
        cpu.Write32(0xc0000ffc, 0x81fe3456);
        Check(0xdffff000, initial);
        cpu.Write32(0xc0001ffc, 0x12345678);
        Check(0xc0000000, next);
        cpu.MemoryMode = Sh7095MemoryMode.Cached;
        Check(0xc0100000, next);
        cpu.MemoryMode = Sh7095MemoryMode.DirectMapped;
        cpu.Write32(0xdffffffc, 0x81fe3456);
        Check(0xc0010000, initial);
    }

    [Theory]
    [InlineData(0x6010, 0u, 0xffffff81u)]
    [InlineData(0x6010, 1u, 0xfffffffeu)]
    [InlineData(0x6011, 0u, 0xffff81feu)]
    [InlineData(0x6012, 0u, 0x81fe3456u)]
    public void DirectWordsAreLiveAtBothExternalAliases(int instruction, uint offset, uint expected)
    {
        var bus = new WordDataBus { Instruction = (ushort)instruction };
        using var cpu = new Cpu7095(bus) { MemoryMode = Sh7095MemoryMode.DirectMapped, UseDynarec = true };
        uint Load(uint address)
        {
            cpu.ProgramCounter = 0;
            cpu.WriteGeneralRegister(1, address);
            bus.Reads.Clear();
            Assert.Equal(1, cpu.Execute(1));
            return cpu.ReadGeneralRegister(0);
        }
        uint source = WordDataBus.Start + offset;
        Assert.Equal(expected, Load(source));
        Assert.DoesNotContain(source, bus.Reads);
        Assert.Equal(expected, Load(source + 0x20000000u));
        Assert.DoesNotContain(source, bus.Reads);
        bus.Words.AsSpan().Clear();
        bus.Publish();
        Assert.Equal(0u, Load(source));
        uint deviceValue = instruction switch { 0x6010 => 0xffffffabu, 0x6011 => 0x6011u, _ => 0x41424344u };
        Assert.Equal(deviceValue, Load(source + 4));
        Assert.Equal(1, bus.Reads.Count(a => a == source + 4));
        cpu.MemoryMode = Sh7095MemoryMode.Cached;
        Assert.Equal(deviceValue, Load(source));
        Assert.Equal(1, bus.Reads.Count(a => a == source));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void LinkedWordsCheckLiveCodeAndStopBeforeTheFirstEvent(int change)
    {
        static WordBus Loop() => new(0x7101, 0x7202, 0x7301, 0x7401, 0x7502, 0x7601, 0xaff8, 0x7701, 9, 9, 9, 9);
        WordBus expected = Loop(), actual = Loop();
        using var reference = new Sh2<WordBus>(expected);
        using var cpu = new Sh2<WordBus>(actual) { UseNativeMappedReads = true, UseDynarec = true };
        reference.Reset();
        cpu.Reset();
        reference.StatusRegister = cpu.StatusRegister = 0;
        byte[] left = new byte[Sh2<WordBus>.ContextSize], right = new byte[left.Length];
        void Compare(int clocks)
        {
            Assert.Equal(reference.Execute(clocks), cpu.Execute(clocks));
            reference.SaveContext(left);
            cpu.SaveContext(right);
            Assert.Equal(left, right);
            Assert.Equal(expected.Time, actual.Time);
            Assert.Equal(expected.ReturnPc, actual.ReturnPc);
        }
        Compare(360);
        Assert.True(actual.VersionReads < expected.VersionReads);
        foreach (int budget in new[] { 1, 359, 2, 358, 3, 357 }) Compare(budget);
        void OnEvent(WordBus bus, Sh2<WordBus> owner)
        {
            if (change == 0) bus.Write16(4, 0x7303);
            if (change == 1) owner.SetInterrupt(4, 32);
            if (change == 2) owner.YieldExecution();
        }
        expected.Deadline = actual.Deadline = expected.Time + 37;
        expected.OnEvent = () => OnEvent(expected, reference);
        actual.OnEvent = () => OnEvent(actual, cpu);
        Compare(113);
        Compare(57);
        cpu.ClearCodeCache();
        Compare(38);
    }

    [Theory]
    [InlineData(0x8b01, 0, 3, 0)]
    [InlineData(0x8901, 1, 3, 0)]
    [InlineData(0x8f01, 0, 2, 1)]
    [InlineData(0x8d01, 1, 2, 1)]
    [InlineData(0xa001, 0, 2, 1)]
    public void BranchChargeDeliversDeadlineBeforeNextFetch(int opcode, uint t, int eventCycle, uint slot)
    {
        static (ulong Raised, uint ReturnPc, uint Slot, byte[] State) Execute(
            bool native, ushort branch, uint status, ulong deadline)
        {
            var bus = new WordBus(branch, 0x7101, 0x7201, 9, 0x7301, 9, 9, 9);
            using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, UseNativeMappedReads = native };
            cpu.Reset();
            cpu.StatusRegister = status;
            ulong raised = 0;
            bus.Deadline = deadline;
            bus.OnEvent = () =>
            {
                raised = bus.Time;
                cpu.SetInterrupt(4, 32);
            };
            cpu.Execute(4);
            var context = new byte[Sh2<WordBus>.ContextSize];
            cpu.SaveContext(context);
            Assert.Equal(cpu.Cycles, bus.Time);
            Assert.Equal(0u, cpu.R[2]);
            return (raised, bus.ReturnPc, cpu.R[1], context);
        }

        var expected = Execute(false, (ushort)opcode, t, (ulong)eventCycle);
        var actual = Execute(true, (ushort)opcode, t, (ulong)eventCycle);
        Assert.Equal((ulong)eventCycle, actual.Raised);
        Assert.Equal(6u, actual.ReturnPc);
        Assert.Equal(slot, actual.Slot);
        Assert.Equal(expected.State, actual.State);
    }

    [Fact]
    public void ShortSliceDoesNotSplitTheNextCompleteLoopIntoMoreBodies()
    {
        static int Bodies(bool linked)
        {
            var bus = new WordBus(0x7101, 0x7202, 0x7301, 0x7401, 0x7502, 0x7601, 0xaff8, 0x7701, 9, 9, 9, 9);
            using var cpu = new Sh2<WordBus>(bus) { UseNativeMappedReads = linked, UseDynarec = true, ProgramCounter = 0 };
            foreach (int time in new[] { 360, 2, 358, 1, 359, 3, 357, 360 }) cpu.Execute(time);
            Assert.Equal(200u, cpu.R[1]);
            Assert.Equal(400u, cpu.R[2]);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            object frontend = cpu.GetType().GetField("_portableFrontend", flags)!.GetValue(cpu)!;
            return ((System.Collections.IDictionary)frontend.GetType().GetField("_sequences", flags)!.GetValue(frontend)!).Count;
        }
        Assert.Equal(Bodies(false), Bodies(true));
    }

    private sealed class WordBus(params ushort[] words) : ISh2Bus, ISh2NativeIdleBus, ISh2NativeMappedBus
    {
        private readonly byte[] _image = System.Runtime.InteropServices.MemoryMarshal.AsBytes(words.AsSpan()).ToArray();
        internal int VersionReads;
        internal bool Writable;
        internal int WordStores;
        public uint FetchMapVersion { get { VersionReads++; return 0; } }
        public Sh2NativeReadMap GetNativeReadMap() => new(default)
        {
            WordRegions = new Sh2WordReadRegion[] { Writable ? Sh2WordReadRegion.Ram(0, _image) : new(0, _image) },
            StableInstructionWindows = true
        };
        internal ulong Deadline = ulong.MaxValue;
        internal Action? OnEvent;
        internal ulong Time;
        internal byte Data;
        internal int Reads;
        internal Action<uint>? OnRead;
        internal bool Stable = true;
        internal int? FetchWait;
        internal int PageSize = int.MaxValue;
        internal int Mappings;
        public bool TryGetNativeIdleClocks(uint firstAddress, int count, out int clocks)
        {
            clocks = count * (1 + FetchWait.GetValueOrDefault()) + 1;
            return Stable;
        }
        public bool DeferClockUpdates => true;
        public ulong NextEventCycle => Deadline;
        public void AdvanceCycles(int cycles)
        {
            Time += (uint)cycles;
            if (Time < Deadline) return;
            Deadline = ulong.MaxValue;
            OnEvent?.Invoke();
        }

        public bool TryMapInstructionWords(uint address, out ReadOnlyMemory<byte> memory, out uint start)
        {
            memory = _image;
            start = 0;
            return FetchWait is null && address < _image.Length;
        }

        public bool TryMapFetch(uint address, out ReadOnlyMemory<byte> memory, out uint start, out int waitStates)
        {
            if (Mappings++ == 0 && BitConverter.IsLittleEndian)
                for (int i = 0; i < _image.Length; i += 2)
                    (_image[i], _image[i + 1]) = (_image[i + 1], _image[i]);
            start = address / (uint)PageSize * (uint)PageSize;
            memory = _image.AsMemory((int)start, Math.Min(_image.Length - (int)start, PageSize));
            waitStates = FetchWait!.Value;
            return true;
        }
        public bool TryPeekStableByte(uint address, out byte value)
        {
            value = Data;
            return Stable;
        }

        public byte Read8(uint address) { Reads++; OnRead?.Invoke(address); return Data; }
        public ushort Read16(uint address) => throw new InvalidOperationException();
        internal uint ReturnPc;
        public uint Read32(uint address) => address switch
        {
            0 => 0,
            4 => 0x1000,
            32 * 4 => 8,
            _ => throw new InvalidOperationException()
        };
        public void Write8(uint address, byte value) => throw new InvalidOperationException();
        public void Write16(uint address, ushort value)
        {
            WordStores++;
            BitConverter.TryWriteBytes(_image.AsSpan((int)address), value);
        }
        public void Write32(uint address, uint value)
        {
            if (address == 0xff8) ReturnPc = value;
            else if (address != 0xffc) throw new InvalidOperationException();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BusSeesLiveRegistersAndContextRestoresAllSixteen(bool native)
    {
        var bus = new WordBus(0xe123, 0x6010, 0x7101) { Data = 0xfe, Stable = false };
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        for (int i = 0; i < cpu.R.Length; i++) cpu.R[i] = (uint)(i + 1);
        bus.OnRead = address =>
        {
            Assert.Equal(0x23u, address);
            Assert.Equal(address, cpu.R[1]);
            cpu.R[1] = 0x50;
        };
        cpu.Execute(3);
        Assert.Equal(1, bus.Reads);
        Assert.Equal(0xfffffffeu, cpu.R[0]);
        Assert.Equal(0x51u, cpu.R[1]);
        var saved = new byte[Sh2<WordBus>.ContextSize];
        cpu.SaveContext(saved);
        Span<uint> registers = cpu.R;
        registers.Clear();
        cpu.LoadContext(saved);
        Assert.Equal(0xfffffffeu, cpu.R[0]);
        Assert.Equal(0x51u, cpu.R[1]);
        for (int i = 2; i < cpu.R.Length; i++) Assert.Equal((uint)(i + 1), cpu.R[i]);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(null, 2)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    public void VariableCostAndDelaySlotRespectEveryBusDeadline(int? wait, int count)
    {
        // DMULS, STS MACL, DT, BF/S, ADD (slot), ADD (fall-through), BRA, NOP.
        WordBus Map() => new WordBus(0x301d, 0x021a, 0x4310, 0x8f01, 0x7201, 0x7202, 0xaffe, 0x0009)
            { FetchWait = wait };
        WordBus reference = Map(), actual = Map();
        using var expected = new Sh2<WordBus>(reference) { UseDynarec = false, AccelerateIdleLoops = false };
        using var cpu = new Sh2<WordBus>(actual) { UseDynarec = true, AccelerateIdleLoops = false };
        reference.OnEvent = expected.RequestExecutionExit;
        actual.OnEvent = cpu.RequestExecutionExit;
        int budget = 6 * (wait.GetValueOrDefault() + 1) + 1;
        for (int clocks = 1; clocks <= budget; clocks++)
        {
            foreach (var chip in new[] { expected, cpu })
            {
                chip.ProgramCounter = 0;
                chip.R[0] = unchecked((uint)-7);
                chip.R[1] = 9;
                chip.R[2] = 0;
                chip.R[3] = (uint)count;
                chip.StatusRegister = 0;
            }
            reference.Deadline = reference.Time + (uint)clocks;
            actual.Deadline = actual.Time + (uint)clocks;
            Compare(budget);
            Compare(1);
        }

        void Compare(int cycles)
        {
            Assert.Equal(expected.Execute(cycles), cpu.Execute(cycles));
            Assert.Equal(expected.ProgramCounter, cpu.ProgramCounter);
            Assert.Equal(expected.StatusRegister, cpu.StatusRegister);
            Assert.Equal(expected.MultiplyAccumulator, cpu.MultiplyAccumulator);
            Assert.Equal(expected.R[2], cpu.R[2]);
            Assert.Equal(expected.R[3], cpu.R[3]);
            Assert.Equal(expected.Cycles, cpu.Cycles);
            Assert.Equal(reference.Time, actual.Time);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void BranchWaitPreservesTheSlotAcrossCyclesAndDeviceWrites(bool native, bool extra)
    {
        foreach (uint start in extra ? new uint[] { 0, 2 } : new uint[] { 2 })
        foreach (int? wait in new int?[] { null, 2 })
        {
            WordBus Map() => new WordBus(0x0009, extra ? (ushort)0xaffd : (ushort)0xaffe, 0x0009)
                { FetchWait = wait, Deadline = 44 };
            WordBus fast = Map(), reference = Map();
            using var expected = new Sh2<WordBus>(reference)
                { UseDynarec = false, AccelerateIdleLoops = false, ProgramCounter = start };
            using var actual = new Sh2<WordBus>(fast)
                { UseDynarec = native, AccelerateIdleLoops = true, ProgramCounter = start };
            ushort slot = wait.HasValue && BitConverter.IsLittleEndian ? (ushort)0x0170 : (ushort)0x7001;
            reference.OnEvent = () => reference.Write16(4, slot);
            fast.OnEvent = () => fast.Write16(4, slot);
            foreach (int budget in new[] { 22, 1, 2, 45, 1, 3, 5, 28 })
            {
                Assert.Equal(expected.Execute(budget), actual.Execute(budget));
                Assert.Equal(expected.ProgramCounter, actual.ProgramCounter);
                Assert.Equal(expected.R[0], actual.R[0]);
                Assert.Equal(reference.Time, fast.Time);
            }
            Assert.NotEqual(0u, actual.R[0]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ControlUsesBranchPcAndExecutesTheSlotOnce(bool native)
    {
        var bus = new WordBus(0xe001, 0x8801, 0x8900, 0x7010, 0x7002, 0x8800, 0x8900, 0x7004,
            0x7008, 0xa000, 0x7001, 0x7002);
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        cpu.Execute(3);
        Assert.Equal(8u, cpu.ProgramCounter);
        Assert.Equal(1u, cpu.R[0]);
        cpu.Execute(3);
        Assert.Equal(14u, cpu.ProgramCounter);
        Assert.Equal(3u, cpu.R[0]);
        cpu.Execute(3);
        Assert.Equal(20u, cpu.ProgramCounter);
        Assert.Equal(15u, cpu.R[0]);
        cpu.Execute(1);
        Assert.Equal(22u, cpu.ProgramCounter);
        Assert.Equal(16u, cpu.R[0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BigEndianFetchHonoursWaitStatesAndChangesPageBeforeTheLoad(bool native)
    {
        var bus = new WordBus(0xe001, 0x7001, 0xc701, 0x7101, 0x7102, 0x6210)
        {
            Data = 0xfc, FetchWait = 2, PageSize = 8, Stable = false
        };
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        Assert.Equal(9, cpu.Execute(9));
        Assert.Equal(12u, cpu.R[0]);
        Assert.Equal(1, bus.Mappings);
        Assert.Equal(9, cpu.Execute(9));
        Assert.Equal(3u, cpu.R[1]);
        Assert.Equal(0xfffffffc, cpu.R[2]);
        Assert.Equal(1, bus.Reads);
        Assert.Equal(3, bus.Mappings);
        Assert.Equal(18ul, bus.Time);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LiveInstructionWordsRespectTailMutationBudgetAndEvent(bool native)
    {
        var bus = new WordBus(0xe005, 0x7002, 0x7003, 0x7004);
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        Assert.Equal(4, cpu.Execute(4));
        Assert.Equal(14u, cpu.R[0]);
        bus.Write16(6, 0x70ff);
        cpu.ProgramCounter = 0;
        Assert.Equal(4, cpu.Execute(4));
        Assert.Equal(9u, cpu.R[0]);
        cpu.ProgramCounter = 0;
        Assert.Equal(2, cpu.Execute(2));
        Assert.Equal(7u, cpu.R[0]);
        Assert.Equal(4u, cpu.ProgramCounter);
        Assert.Equal(2, cpu.Execute(2));
        Assert.Equal(9u, cpu.R[0]);

        cpu.ProgramCounter = 0;
        bus.Deadline = cpu.Cycles + 2;
        bus.OnEvent = () =>
        {
            Assert.Equal(5u, cpu.R[0]);
            bus.Write16(4, 0x7009);
        };
        Assert.Equal(4, cpu.Execute(4));
        Assert.Equal(15u, cpu.R[0]);
        Assert.Equal(8u, cpu.ProgramCounter);
        Assert.Equal(cpu.Cycles, bus.Time);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PollingMatchesIndividualInstructionsOnBothSidesOfEveryBoundary(bool native, bool delayed)
    {
        ushort[] code = delayed ? [0x6020, 0x2018, 0x8dfc, 0x7401] : [0xc403, 0x4011, 0x89fc];
        var referenceBus = new WordBus(code);
        var bus = new WordBus(code);
        using var reference = new Sh2<WordBus>(referenceBus) { AccelerateIdleLoops = false };
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native };
        byte[] expected = new byte[Sh2<WordBus>.ContextSize], actual = new byte[expected.Length];
        foreach (var chip in new[] { reference, cpu })
        {
            chip.ProgramCounter = 0;
            chip.R[1] = 128;
            chip.R[2] = 0x3000;
            chip.R[4] = uint.MaxValue - 1;
            chip.GlobalBase = 0x1000;
        }
        foreach (int budget in new[] { 70, 1, 4, 2, 3, 5, 6, 9, 12, 1 })
        {
            Assert.Equal(reference.Execute(budget), cpu.Execute(budget));
            reference.SaveContext(expected);
            cpu.SaveContext(actual);
            Assert.Equal(expected, actual);
            Assert.Equal(referenceBus.Time, bus.Time);
        }
        Assert.True(bus.Reads < referenceBus.Reads);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PollingCannotSkipInputChangeOrStopAtAnEvent(bool native)
    {
        var bus = new WordBus(0x6020, 0x2018, 0x8dfc, 0x7401) { Deadline = 16 };
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        cpu.R[1] = 128;
        cpu.R[2] = 0x3000;
        bus.OnEvent = () =>
        {
            Assert.Equal(16ul, bus.Time);
            Assert.Equal(3u, cpu.R[4]);
            bus.Data = 128;
            cpu.RequestExecutionExit();
        };
        Assert.Equal(16, cpu.Execute(60));
        Assert.True(cpu.ExecutionStopped);
        Assert.Equal(2u, cpu.ProgramCounter);
        Assert.Equal(0xffffff80u, cpu.R[0]);
        Assert.Equal(3, cpu.Execute(3));
        Assert.Equal(8u, cpu.ProgramCounter);
        Assert.Equal(4u, cpu.R[4]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PollingPreservesVolatileReadsAndRejectsADependentDelaySlot(bool native)
    {
        var bus = new WordBus(0x6020, 0x2018, 0x8dfc, 0x7401) { Stable = false };
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        cpu.R[1] = 128;
        cpu.R[2] = 0x3000;
        Assert.Equal(30, cpu.Execute(30));
        Assert.Equal(6, bus.Reads);
        bus.Stable = true;
        bus.Write16(6, 0x7201); // ADD #1,R2 changes the address read in the following turn.
        Assert.Equal(30, cpu.Execute(30));
        Assert.Equal(12, bus.Reads);
        Assert.Equal(0x3006u, cpu.R[2]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TimerCaptureIsVisibleOnFirstReadOfFollowingSlice(bool native)
    {
        var bus = new WordBus(0x6020, 0x2018, 0x8dfc, 0x7401);
        using var chip = new RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(bus)
        {
            MemoryMode = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts.Sh7095MemoryMode.DirectMapped,
            ProgramCounter = 0,
            UseDynarec = native
        };
        chip[1] = 128;
        chip[2] = 0xfffffe11;
        Assert.Equal(35, chip.Execute(35));
        Assert.Equal(7u, chip[4]);
        Assert.Equal(0u, chip.ProgramCounter);
        chip.CaptureTimerInput();
        Assert.Equal(4, chip.Execute(4));
        Assert.Equal(8u, chip.ProgramCounter);
        Assert.Equal(8u, chip[4]);
        Assert.NotEqual(0u, chip[0] & 0x80);
        Assert.Equal(0u, chip.StatusRegister & 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PollingAcceptsInterruptAfterTheInterruptedInstruction(bool native)
    {
        var bus = new WordBus(0x6020, 0x2018, 0x8dfc, 0x7401, 0xe122) { Deadline = 16 };
        using var cpu = new Sh2<WordBus>(bus) { UseDynarec = native, ProgramCounter = 0 };
        cpu.R[1] = 128;
        cpu.R[2] = 0x3000;
        cpu.R[15] = 0x1000;
        bus.OnEvent = () => cpu.SetInterrupt(4, 32);
        Assert.Equal(22, cpu.Execute(22));
        Assert.Equal(2u, bus.ReturnPc);
        Assert.Equal(0x22u, cpu.R[1]);
        Assert.Equal(10u, cpu.ProgramCounter);
        Assert.Equal(3u, cpu.R[4]);
        Assert.Equal(0x40u, cpu.StatusRegister & 0xf0);
    }

    private sealed class Bus : ISh2Bus
    {
        internal ushort Opcode;
        internal Action<uint>? OnFetch;
        internal readonly List<uint> Fetches = [];
        public void AdvanceCycles(int cycles) { }
        public int WaitStates(uint address, bool write) => 0;

        public ushort Read16(uint address)
        {
            Fetches.Add(address);
            OnFetch?.Invoke(address);
            return Opcode;
        }

        public byte Read8(uint address) => throw new InvalidOperationException();
        public uint Read32(uint address) => throw new InvalidOperationException();
        public void Write8(uint address, byte value) => throw new InvalidOperationException();
        public void Write16(uint address, ushort value) => throw new InvalidOperationException();
        public void Write32(uint address, uint value) => throw new InvalidOperationException();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(256)]
    public void SequenceConsumesEachFetchOnceAcrossMissInvalidationAndStop(int capacity)
    {
        var bus = new Bus();
        using var cpu = new Sh2<Bus>(bus)
        {
            CompiledBlockCacheCapacity = capacity, UseDynarec = true, ProgramCounter = 0x1000
        };
        bus.OnFetch = address =>
        {
            bus.Opcode = address switch
            {
                0x1000 => 0xe007, // MOV #7,R0
                0x1002 => 0x7003, // ADD #3,R0
                0x1004 => 0x70ff, // ADD #-1,R0
                _ => 0x7001
            };
            if (address == 0x1002) cpu.ClearCodeCache();
            if (address == 0x1006) cpu.RequestExecutionExit();
        };
        Assert.Equal(4, cpu.Execute(20));
        Assert.Equal(10u, cpu.R[0]);
        Assert.Equal(0x1008u, cpu.ProgramCounter);
        Assert.Equal(2, cpu.Execute(2));
        Assert.Equal(12u, cpu.R[0]);
        Assert.Equal(0x100cu, cpu.ProgramCounter);
        Assert.Equal(new uint[] { 0x1000, 0x1002, 0x1004, 0x1006, 0x1008, 0x100a }, bus.Fetches);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(256)]
    public void FetchedWordAndCurrentPcAreIndependent(int capacity)
    {
        var bus = new Bus();
        using var cpu = new Sh2<Bus>(bus) { CompiledBlockCacheCapacity = capacity, UseDynarec = true };

        void Execute(uint pc, ushort opcode, uint expected)
        {
            cpu.ProgramCounter = pc;
            bus.Opcode = opcode;
            int count = bus.Fetches.Count;
            Assert.Equal(1, cpu.Execute(1));
            Assert.Equal(count + 1, bus.Fetches.Count);
            Assert.Equal(pc, bus.Fetches[^1]);
            Assert.Equal(pc + 2, cpu.ProgramCounter);
            Assert.Equal(expected, cpu.R[0]);
        }

        Execute(0x1000, 0xc701, 0x1008); // MOVA @(1,PC),R0
        Execute(0x1002, 0xc701, 0x1008);
        Execute(0x0600_0100, 0xc701, 0x0600_0108);
        Execute(0x1000, 0xe012, 0x12);
        Execute(0x1000, 0xe0fe, 0xffff_fffe);
        cpu.AccelerateIdleLoops = !cpu.AccelerateIdleLoops;
        Execute(0x1000, 0xc701, 0x1008);
        cpu.ClearCodeCache();
        Execute(0x1000, 0xe012, 0x12);
    }
}
