using RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

namespace RetroMediaLab.Chips.Tests.CPU.Motorola.M68000;

public sealed class M68000DynarecCacheTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReuseKeepsRegistersImmediateAndChangedGroup(bool prefetch)
    {
        var reference = Run(false);
        var native = Run(true);
        Assert.Equal(reference.Reads, native.Reads);
        Assert.Equal(reference.Context, native.Context);
        Assert.Equal(0, native.Cold);
        Assert.Equal(2, native.Builds); // MOVEQ, ADDQ.L

        (uint[] Reads, byte[] Context, long Cold, long Builds) Run(bool dynarec)
        {
            var bus = new WordBus();
            using var cpu = new Cpu68000<WordBus>(bus, new(Prefetch: prefetch)) { UseDynamicBlocks = dynarec };
            cpu.SetRegister(Cpu68000Register.PrefetchAddress, 0x1000);
            bus.Words[0] = 0x7003; // MOVEQ #3,D0
            bus.Words[1] = 0x72fe; // MOVEQ #-2,D1
            bus.Words[2] = 0x7407; // MOVEQ #7,D2
            cpu.Run(12);
            Assert.Equal(3u, cpu.GetRegister(Cpu68000Register.D0));
            Assert.Equal(0xfffffffeu, cpu.GetRegister(Cpu68000Register.D1));
            Assert.Equal(7u, cpu.GetRegister(Cpu68000Register.D2));
            bus.Words[0] = 0x5280; // ADDQ.L #1,D0
            cpu.SetRegister(Cpu68000Register.PC, 0);
            cpu.Run(20);
            Assert.Equal(4u, cpu.GetRegister(Cpu68000Register.D0));
            Assert.Equal(2u, cpu.GetRegister(Cpu68000Register.PC));
            var context = new byte[Cpu68000<WordBus>.ContextSize];
            cpu.SaveContext(context);
            return (bus.Reads.ToArray(), context, cpu.NativeFallbackInstructionCount, cpu.NativeBlockBuildCount);
        }
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 7)]
    [InlineData(true, 7)]
    public void SliceKeepsFetchOrderAcrossRefreshExitAndIrqDelay(bool prefetch, int refresh)
    {
        var config = new Cpu68000Configuration(Prefetch: prefetch, RefreshPeriod: refresh,
            RefreshStall: refresh == 0 ? 0 : 2);
        WordBus Map()
        {
            var bus = new WordBus();
            Array.Fill(bus.Words, (ushort)0x7003);
            bus.Words[1] = 0x5280; // ADDQ.L #1,D0
            bus.Words[2] = 0x7401; // MOVEQ #1,D2
            bus.Words[3] = 0x0682; // ADDI.L #$00010002,D2
            bus.Words[4] = 1;
            bus.Words[5] = 2;
            return bus;
        }

        WordBus a = Map(), b = Map();
        using var reference = new Cpu68000<WordBus>(a, config);
        using var native = new Cpu68000<WordBus>(b, config) { UseDynamicBlocks = true };
        native.EnableNativeProfiling(true);
        foreach (var cpu in new[] { reference, native })
            cpu.SetRegister(Cpu68000Register.PrefetchAddress, 0x1000);
        a.OnRead = address => { if (address == 6) reference.RequestExecutionExit(); };
        b.OnRead = address => { if (address == 6) native.RequestExecutionExit(); };
        Compare(cpu => cpu.Run(100));
        Assert.Equal(prefetch ? 6u : 12u, native.ProgramCounter);
        Assert.Equal(1, native.GetNativeProfile().BoundaryExits);
        a.OnRead = b.OnRead = null;
        Compare(cpu => cpu.SetIrqDelay(0));
        Assert.Equal(1, native.NativeDelayedBlockEntryCount);
        Assert.Equal(0x10003u, native.GetRegister(Cpu68000Register.D2));
        Compare(cpu => cpu.Run(101));
        Compare(cpu => cpu.Run(113));
        Assert.Equal(0, native.NativeFallbackInstructionCount);

        void Compare(Action<Cpu68000<WordBus>> execute)
        {
            execute(reference);
            execute(native);
            Assert.Equal(a.Reads, b.Reads);
            var expected = new byte[Cpu68000<WordBus>.ContextSize];
            var actual = new byte[expected.Length];
            reference.SaveContext(expected);
            native.SaveContext(actual);
            Assert.Equal(expected, actual);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void FixedRegistersKeepTheirAddressAndTransferOrder(bool direct, bool multiple)
    {
        var reference = Run(false);
        var native = Run(true);
        Assert.Equal(reference.Reads, native.Reads);
        Assert.Equal(reference.Context, native.Context);

        (uint[] Reads, byte[] Context) Run(bool dynarec)
        {
            var bus = new WordBus();
            using var cpu = new Cpu68000<WordBus>(bus, new(Prefetch: true))
            {
                UseNativeGuestRegisters = direct,
                UseDynamicBlocks = dynarec
            };
            cpu.SetRegister(Cpu68000Register.PrefetchAddress, 0x1000);
            cpu.SetRegister(Cpu68000Register.SP, 0x100);
            cpu.SetRegister(Cpu68000Register.A0, 0x100);
            bus.Words[0] = multiple ? (ushort)0x4cd8 : (ushort)0x4e75; // MOVEM.L (A0)+,D0/D3/A1 or RTS
            bus.Words[1] = 0x0209;
            bus.Words[0x81] = 0x0040;
            bus.Words[0x82] = 0xabcd;
            bus.Words[0x83] = 0x1234;
            bus.Words[0x84] = 0x7890;
            bus.Words[0x85] = 0xfedc;
            cpu.Run(1);
            if (multiple)
            {
                Assert.Equal(0x40u, cpu.GetRegister(Cpu68000Register.D0));
                Assert.Equal(0xabcd1234u, cpu.GetRegister(Cpu68000Register.D3));
                Assert.Equal(0x7890fedcu, cpu.GetRegister(Cpu68000Register.A1));
                Assert.Equal(0x10cu, cpu.GetRegister(Cpu68000Register.A0));
            }
            else
            {
                Assert.Equal(0x40u, cpu.GetRegister(Cpu68000Register.PC));
                Assert.Equal(0x104u, cpu.GetRegister(Cpu68000Register.SP));
            }
            if (dynarec) Assert.Equal(1, cpu.NativeBlockEntryCount);
            var context = new byte[Cpu68000<WordBus>.ContextSize];
            cpu.SaveContext(context);
            return (bus.Reads.ToArray(), context);
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void MappedFetchKeepsQueuedWordRefreshAndBusObservation(bool prefetch, bool observed)
    {
        var config = new Cpu68000Configuration(Prefetch: prefetch, RefreshPeriod: 11, RefreshStall: 2);
        var a = new CodeBus(observed);
        var b = new CodeBus(observed);
        using var reference = new Cpu68000<CodeBus>(a, config);
        using var native = new Cpu68000<CodeBus>(b, config) { UseDynamicBlocks = true };
        foreach (var cpu in new[] { reference, native })
            cpu.SetRegister(Cpu68000Register.PrefetchAddress, 0x1000);
        Run(12);
        // The queued instruction still belongs to the old mapping.
        foreach (var bus in new[] { a, b })
        {
            bus.Set(6, 0x72ff);
            bus.Remap(0x7403);
        }
        Run(16);
        Assert.Equal(prefetch ? 0u : 3u, native.GetRegister(Cpu68000Register.D2));
        foreach (var bus in new[] { a, b }) bus.Set(10, 0x7601);
        Run(28); // Six four-cycle instructions and two refresh stalls.
        Assert.Equal(1u, native.GetRegister(Cpu68000Register.D3));
        reference.SetCycleRatio(3, 1);
        native.SetCycleRatio(3, 1);
        Run(52);
        reference.SetCycleRatio(1, 0);
        native.SetCycleRatio(1, 0);
        if (observed)
        {
            a.Stop = reference.RequestExecutionExit;
            b.Stop = native.RequestExecutionExit;
        }
        Run(96);
        if (observed) Assert.Equal(a.Reads, b.Reads);
        Assert.Equal(0, native.NativeFallbackInstructionCount);

        void Run(uint deadline)
        {
            reference.Run(deadline);
            native.Run(deadline);
            var expected = new byte[Cpu68000<CodeBus>.ContextSize];
            var actual = new byte[expected.Length];
            reference.SaveContext(expected);
            native.SaveContext(actual);
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void TakenBranchRechecksMappingBetweenTwoPrefetchReads()
    {
        foreach (bool dynarec in new[] { false, true })
        {
            var bus = new CodeBus(true);
            bus.Set(0xfffa, 0x6002); // BRA.S to the last word of the observed bank
            bus.Set(0xfffe, 0x7602); // MOVEQ #2,D3
            bus.SwitchOnRead = 0xfffe;
            using var cpu = new Cpu68000<CodeBus>(bus) { UseDynamicBlocks = dynarec };
            cpu.SetRegister(Cpu68000Register.PC, 0xfffa);
            cpu.Run(18);
            Assert.Equal(0x10002u, cpu.ProgramCounter);
            Assert.Equal(2u, cpu.GetRegister(Cpu68000Register.D3));
            Assert.Equal(3u, cpu.GetRegister(Cpu68000Register.D2));
            Assert.Equal(1, bus.CodeMemoryVersion);
        }
    }

    [Fact]
    public void DataBanksChangeWithoutChangingCodeOrBypassingProtection()
    {
        var a = new BankBus();
        var b = new BankBus();
        using var reference = new Cpu68000<BankBus>(a, new(Prefetch: false));
        using var native = new Cpu68000<BankBus>(b, new(Prefetch: false)) { UseDynamicBlocks = true };

        Transfer(0, 0, 0x30004, 0x12345678, 0x12345678);
        Transfer(1, 6, 0x30004, 0xabcdef98, 0x0000ef98);
        Transfer(0, 65536, 0x30004, 0x5555aaaa, 0x12345678);
        Transfer(1, 0, 0x3fffe, 0x11223344, 0x11223344);
        Transfer(0, 0, 0x30004, 0xfedcba98, 0xfedcba98, direct: false);
        Transfer(1, 65536, 0x30004, 0xaaaaaaaa, 0x0000ef98);
        Assert.Equal(0, native.NativeFallbackInstructionCount);

        void Transfer(int bank, int minimum, uint address, uint value, uint expected, bool direct = true)
        {
            a.Map(bank, minimum, direct);
            b.Map(bank, minimum, direct);
            foreach (var cpu in new[] { reference, native })
            {
                cpu.SetRegister(Cpu68000Register.PC, 0);
                cpu.SetRegister(Cpu68000Register.A0, address);
                cpu.SetRegister(Cpu68000Register.D0, value);
                cpu.Run((uint)cpu.Cycles + 1);
                cpu.Run((uint)cpu.Cycles + 1);
                Assert.Equal(expected, cpu.GetRegister(Cpu68000Register.D1));
            }
            Assert.Equal(reference.Cycles, native.Cycles);
            Assert.Equal(a.First, b.First);
            Assert.Equal(a.Second, b.Second);
            Assert.Equal(a.Next, b.Next);
        }
    }

    [Fact]
    public void ByteProtectionChecksTheGuestAddressBeforeByteSwapping()
    {
        foreach (bool dynarec in new[] { false, true })
        {
            var bus = new BankBus();
            bus.SetCode(0, 0x1080); // MOVE.B D0,(A0)
            using var cpu = new Cpu68000<BankBus>(bus, new(Prefetch: false)) { UseDynamicBlocks = dynarec };

            Write(4, 5, 0x11);
            Write(5, 5, 0x22);
            Assert.Equal(0x0022u, bus.Read16(0x30004));
            Write(4, 4, 0x33);
            Write(5, 6, 0x44);
            Assert.Equal(0x3322u, bus.Read16(0x30004));
            Write(4, 0, 0x55);
            Assert.Equal(0x5522u, bus.Read16(0x30004));

            void Write(uint offset, int minimum, byte value)
            {
                bus.Map(0, minimum);
                cpu.SetRegister(Cpu68000Register.D0, value);
                cpu.SetRegister(Cpu68000Register.A0, 0x30000 + offset);
                cpu.SetRegister(Cpu68000Register.PC, 0);
                cpu.Run((uint)cpu.Cycles + 1);
            }
        }
    }

    internal sealed class BankBus : ICpu68000Bus, ICpu68000ProtectedMemoryBus, ICpu68000VersionedCodeBus
    {
        private readonly byte[] _code = new byte[65536];
        internal readonly byte[] First = new byte[65536], Second = new byte[65536], Next = new byte[65536];
        private byte[] _selected;
        private int _minimum;
        private bool _direct;
        public long DirectMemoryVersion { get; private set; }
        public long CodeMemoryVersion => 0;

        public BankBus()
        {
            _selected = First;
            _code[0] = 0x80; _code[1] = 0x20; // MOVE.L D0,(A0)
            _code[2] = 0x10; _code[3] = 0x22; // MOVE.L (A0),D1
        }

        internal void SetCode(int offset, ushort value)
            => System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(_code.AsSpan(offset), value);

        public void Map(int bank, int minimum, bool direct = true)
        {
            _selected = bank == 0 ? First : Second;
            _minimum = minimum;
            _direct = direct;
            DirectMemoryVersion++;
        }

        public void GetDirectMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
        {
            write = page == 4 ? Next : default;
            read = page == 3 && _direct ? _selected : write;
        }

        public void GetProtectedWriteMemory(int page, out Memory<byte> memory, out int minimumOffset)
        {
            memory = page == 3 && _direct ? _selected : default;
            minimumOffset = memory.IsEmpty ? 0 : _minimum;
        }

        public bool TryGetCodeMemory(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
        {
            logicalBase = 0;
            memory = address < _code.Length ? _code : default;
            return !memory.IsEmpty;
        }

        private Span<byte> Word(uint address) =>
            ((address >> 16) switch { 0 => _code, 3 => _selected, 4 => Next, _ => throw new InvalidOperationException() })
            .AsSpan((ushort)address, 2);

        public uint Read16(uint address) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(Word(address));
        public uint ReadMapped16(uint address) => Read16(address);
        public void Write16(uint address, uint value)
        {
            if ((address >> 16) != 3 || (ushort)address >= _minimum)
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(Word(address), (ushort)value);
        }
        public uint Read8(uint address) => throw new InvalidOperationException();
        public uint ReadMapped8(uint address) => throw new InvalidOperationException();
        public void Write8(uint address, uint value)
        {
            if ((address >> 16) != 3) throw new InvalidOperationException();
            if ((ushort)address >= _minimum) _selected[(ushort)address ^ 1] = (byte)value;
        }
        public void AcknowledgeInterrupt(uint level) => throw new InvalidOperationException();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ImmediateLongKeepsTheFirstWordWhenTheBankChanges(bool prefetch, bool observed)
    {
        foreach (bool dynarec in new[] { false, true })
        {
            var bus = new CodeBus(observed);
            bus.Set(0xfffc, 0x203c); // MOVE.L #imm,D0
            bus.Set(0xfffe, 0xabcd);
            bus.Set(0, 0x1213);
            if (observed) bus.SwitchOnRead = 0xfffe;
            using var cpu = new Cpu68000<CodeBus>(bus, new(Prefetch: prefetch)) { UseDynamicBlocks = dynarec };
            cpu.SetRegister(Cpu68000Register.PC, 0xfffc);
            cpu.Run(1);
            Assert.Equal(0x10002u, cpu.ProgramCounter);
            Assert.Equal(observed ? 0xabcd7403u : 0xabcd1213u, cpu.GetRegister(Cpu68000Register.D0));
            Assert.Equal(observed ? 1 : 0, bus.CodeMemoryVersion);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ConditionalExtensionKeepsReadOrderAndPc(bool prefetch, bool taken)
    {
        var a = Run(false);
        var b = Run(true);
        Assert.Equal(a.Trace, b.Trace);
        Assert.Equal(a.Context, b.Context);

        (uint[] Trace, byte[] Context) Run(bool dynarec)
        {
            var bus = new CodeBus(true);
            bus.Set(0, 0x303c); // MOVE.W #imm,D0
            bus.Set(2, taken ? (ushort)1 : (ushort)0);
            bus.Set(4, 0x6600); // BNE.W
            bus.Set(6, 8);
            using var cpu = new Cpu68000<CodeBus>(bus, new(Prefetch: prefetch)) { UseDynamicBlocks = dynarec };
            cpu.SetRegister(Cpu68000Register.PrefetchAddress, 0x1000);
            var reads = new List<uint>();
            bus.OnFetch = reads.Add;
            cpu.Run(1);
            cpu.Run((uint)cpu.Cycles + 1);
            Assert.Equal(taken ? 14u : 8u, cpu.ProgramCounter);
            var state = new byte[Cpu68000<CodeBus>.ContextSize];
            cpu.SaveContext(state);
            return (reads.ToArray(), state);
        }
    }

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 12)]
    public void BranchClockAdjustmentFollowsTheLiveRatio(bool word, int clocks)
    {
        var bus = new CodeBus(false);
        bus.Set(0, word ? (ushort)0x6600 : (ushort)0x6604); // BNE, not taken
        bus.Set(2, 4);
        var config = new Cpu68000Configuration(ClockMultiplier: 7, Prefetch: false);
        using var native = new Cpu68000<CodeBus>(bus, config) { UseDynamicBlocks = true };
        using var reference = new Cpu68000<CodeBus>(bus, config);
        foreach (int ratio in new[] { 1, 2, 1 })
        {
            foreach (var cpu in new[] { reference, native })
            {
                cpu.SetCycleRatio(ratio << 16, 16);
                cpu.SetRegister(Cpu68000Register.SR, 0x2004);
                cpu.SetRegister(Cpu68000Register.PC, 0);
                int before = cpu.Cycles;
                cpu.Run((uint)before + 1);
                Assert.Equal(word ? 4u : 2u, cpu.ProgramCounter);
                Assert.Equal(clocks * config.ClockMultiplier * ratio, cpu.Cycles - before);
            }
            Assert.Equal(reference.Cycles, native.Cycles);
        }
        Assert.Equal(1, native.NativeBlockBuildCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IndexedOperandsAndAliasedRegistersKeepFullProgramCounter(bool direct)
    {
        var bus = new CodeBus(false);
        bus.Set(0, 0x7e10);   // MOVEQ #16,D7
        bus.Set(2, 0x45f1);   // LEA (2,A1,D7.W),A2
        bus.Set(4, 0x7002);
        bus.Set(6, 0x4df2);   // LEA (-2,A2,A4.L),A6
        bus.Set(8, 0xc8fe);
        bus.Set(10, 0x2a0e);  // MOVE.L A6,D5
        bus.Set(12, 0xda85);  // ADD.L D5,D5

        using var reference = new Cpu68000<CodeBus>(bus, new());
        using var native = new Cpu68000<CodeBus>(bus, new()) { UseNativeGuestRegisters = direct, UseDynamicBlocks = true };
        foreach (var cpu in new[] { reference, native })
        {
            cpu.SetRegister(Cpu68000Register.A1, 0x100);
            cpu.SetRegister(Cpu68000Register.A4, 0x20000);
            cpu.SetRegister(Cpu68000Register.PC, 0x10000);
            cpu.SetRegister(Cpu68000Register.PrefetchAddress, 0x1000);
            for (int step = 0; step < 5; step++) cpu.Run((uint)cpu.Cycles + 1);
            Assert.Equal(0x112u, cpu.GetRegister(Cpu68000Register.A2));
            Assert.Equal(0x20110u, cpu.GetRegister(Cpu68000Register.A6));
            Assert.Equal(0x40220u, cpu.GetRegister(Cpu68000Register.D5));
            Assert.Equal(0x1000eu, cpu.ProgramCounter);
        }
        Assert.Equal(5, native.NativeBlockEntryCount);
        var expected = new byte[Cpu68000<CodeBus>.ContextSize];
        var actual = new byte[expected.Length];
        reference.SaveContext(expected);
        native.SaveContext(actual);
        Assert.Equal(expected, actual);
    }

    internal sealed class CodeBus(bool observed) : ICpu68000Bus, ICpu68000VersionedCodeBus, ICpu68000ObservedCodeBus
    {
        private byte[] _data = Bank(0x7001);
        public long CodeMemoryVersion { get; private set; }
        public Action? Stop { get; set; }
        public int Reads { get; private set; }
        public uint? SwitchOnRead { get; set; }
        public Action<uint>? OnFetch { get; set; }

        private static byte[] Bank(ushort word)
        {
            var bytes = new byte[65536];
            for (int i = 0; i < bytes.Length; i += 2)
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i), word);
            return bytes;
        }

        public void Set(int address, ushort word)
            => System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(_data.AsSpan(address), word);

        public void Remap(ushort word)
        {
            _data = Bank(word);
            CodeMemoryVersion++;
        }

        public bool TryGetCodeMemory(uint address, out ReadOnlyMemory<byte> memory, out uint logicalBase)
        {
            logicalBase = address & 0xffff0000u;
            memory = logicalBase <= 0x10000 ? _data : default;
            return !memory.IsEmpty;
        }

        public bool RequiresCodeFetchObservation(uint address) => observed && address < 0x10000;
        public void ObserveCodeFetch(uint address)
        {
            Reads++;
            OnFetch?.Invoke(address);
            Stop?.Invoke();
        }
        public uint ReadMapped16(uint address)
        {
            ObserveCodeFetch(address);
            ushort word = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(_data.AsSpan((ushort)address));
            if (address == SwitchOnRead) Remap(0x7403);
            return word;
        }
        public uint Read16(uint address) => throw new InvalidOperationException();
        public uint Read8(uint address) => throw new InvalidOperationException();
        public uint ReadMapped8(uint address) => throw new InvalidOperationException();
        public void Write8(uint address, uint value) => throw new InvalidOperationException();
        public void Write16(uint address, uint value) => throw new InvalidOperationException();
        public void AcknowledgeInterrupt(uint level) => throw new InvalidOperationException();
    }

    internal sealed class WordBus : ICpu68000Bus
    {
        public ushort[] Words { get; } = new ushort[4097];
        public List<uint> Reads { get; } = [];
        public Action<uint>? OnRead { get; set; }
        public bool Trace { get; init; } = true;
        public uint Read16(uint address)
        {
            if (Trace) Reads.Add(address);
            OnRead?.Invoke(address);
            return Words[address >> 1];
        }

        public uint ReadMapped16(uint address) => Read16(address);
        public uint Read8(uint address) => throw new InvalidOperationException();
        public uint ReadMapped8(uint address) => throw new InvalidOperationException();
        public void Write8(uint address, uint value) => throw new InvalidOperationException();
        public void Write16(uint address, uint value) => throw new InvalidOperationException();
        public void AcknowledgeInterrupt(uint level) => throw new InvalidOperationException();
    }
}
