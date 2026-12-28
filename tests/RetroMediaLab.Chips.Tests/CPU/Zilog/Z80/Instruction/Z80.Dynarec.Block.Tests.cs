using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

namespace RetroMediaLab.Chips.Tests.CPU.Zilog.Z80;

public sealed class Z80DynarecBlockTests
{
    private sealed class BankBus(bool versioned) : ICpuZ80NativeMemoryBus
    {
        private long _version;
        public Memory<byte>[] ReadMap { get; } = Enumerable.Range(0, 64)
            .Select(_ => new Memory<byte>(new byte[1024])).ToArray();
        public byte[] Next { get; } = new byte[1024];
        public int Pages { get; private set; }
        public int Switches { get; private set; }
        public bool TryGetNativeMemoryVersion(out long version)
        {
            version = _version;
            return versioned;
        }
        public void GetNativeMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
        {
            Pages++;
            read = write = ReadMap[page];
        }
        public byte ReadMemory(int address) => ReadMap[(address & 65535) >> 10].Span[address & 1023];
        public void WriteMemory(int address, byte value) => ReadMap[(address & 65535) >> 10].Span[address & 1023] = value;
        public Func<int, byte>? Input { get; set; }
        public byte ReadPort(int port) => Input?.Invoke(port) ?? 255;
        public void WritePort(int port, byte value)
        {
            Switches++;
            ReadMap[0] = Next;
            _version++;
        }
    }

    private static CpuZ80<BankBus> Create(BankBus bus, bool native)
    {
        CpuZ80<BankBus> cpu = new(bus, static _ => 0xff, clockMultiplier: 1) { UseDynarec = native };
        cpu.Reset();
        return cpu;
    }

    private static void Compare(CpuZ80<BankBus> reference, CpuZ80<BankBus> native, uint deadline)
    {
        reference.Run(deadline);
        native.Run(deadline);
        byte[] left = new byte[CpuZ80<BankBus>.ContextSize], right = new byte[left.Length];
        reference.SaveContext(left);
        native.SaveContext(right);
        Assert.Equal(left, right);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InputObservesLiveRegistersAndCanChangeTheDeadlineAndInterruptLine(bool native)
    {
        BankBus bus = new(true);
        new byte[] { 0x3e, 0x12, 0xdb, 0x34, 0x23, 0x76 }.CopyTo(bus.ReadMap[0].Span);
        using var cpu = Create(bus, native);
        int reads = 0;
        bus.Input = port =>
        {
            reads++;
            Assert.Equal(0x1234, port);
            Assert.Equal(0x12, cpu.Context.af.High);
            Assert.Equal(4, cpu.ProgramCounterWord);
            Assert.Equal(18u, cpu.Cycles);
            Assert.Equal(0xdb, cpu.LastFetch);
            cpu.Cycles += 7;
            cpu.HlWord = 0xc040;
            cpu.SetIrqLine(1);
            return 0x57;
        };
        try
        {
            cpu.Run(19);
            Assert.Equal(25u, cpu.Cycles);
            Assert.Equal(4, cpu.ProgramCounterWord);
            Assert.Equal(1, cpu.IrqLineState);
            Assert.Equal(0x57, cpu.Context.af.High);
            cpu.Run(26);
            Assert.Equal(0xc041, cpu.HlWord);
            Assert.Equal(1, reads);
        }
        finally { bus.Input = null; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TransferringRegistersKeepsTheInterruptConnectionOfEachProcessor(bool native)
    {
        var sourceBus = new BankBus(true);
        var targetBus = new BankBus(true);
        int vectors = 0;
        using var source = new CpuZ80<BankBus>(sourceBus, _ => throw new InvalidOperationException());
        using var target = new CpuZ80<BankBus>(targetBus, _ => { vectors++; return 0xff; }) { UseDynarec = native };
        source.Reset();
        CpuZ80State saved = source.Context;
        saved.iff1 = 1;
        saved.irq_state = 1;
        saved.sp.Word = 0x8000;
        target.Context = saved;
        target.Run(1);
        Assert.Equal(1, vectors);
        Assert.Equal(0x38, target.ProgramCounterWord);
        Assert.Equal(0, source.ProgramCounterWord);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OutputSwitchesBankBeforeNextFetch(bool versioned)
    {
        BankBus left = new(versioned), right = new(versioned);
        foreach (var bus in new[] { left, right })
        {
            new byte[] { 0x3e, 3, 0xd3, 4, 0x3e, 5, 0x76 }.CopyTo(bus.ReadMap[0].Span);
            new byte[] { 0x3e, 9, 0x76 }.CopyTo(bus.Next, 4);
        }
        var reference = Create(left, false);
        try
        {
            var native = Create(right, true);
            try
            {
                Compare(reference, native, 18);
                Assert.Equal(1, right.Switches);
                Compare(reference, native, 25);
                Assert.Equal(9, native.Context.af.High);
                int pages = right.Pages;
                Compare(reference, native, 29);
                Assert.Equal(pages + (versioned ? 0 : 64), right.Pages);
            }
            finally { native.Dispose(); }
        }
        finally { reference.Dispose(); }
    }

    [Theory]
    [InlineData(true, 0x03fc)]
    [InlineData(false, 0x03fc)]
    [InlineData(true, 0xfffc)]
    [InlineData(false, 0xfffc)]
    public void BankChangeAffectsOperandAcrossPageInTheSameSlice(bool versioned, int entry)
    {
        BankBus left = new(versioned), right = new(versioned);
        foreach (var bus in new[] { left, right })
        {
            // JP entry, OUT (4),A, LD BC,1234h. OUT replaces page zero.
            new byte[] { 0xc3, (byte)entry, (byte)(entry >> 8) }.CopyTo(bus.ReadMap[0].Span);
            new byte[] { 0xd3, 4, 0x01, 0x34 }.CopyTo(bus.ReadMap[entry >> 10].Span[1020..]);
            if (entry == 0x03fc)
            {
                bus.ReadMap[0].Span[1023] = 0xff;
                bus.Next[1022] = 0x01;
                bus.Next[1023] = 0x34;
                bus.ReadMap[1].Span[0] = 0x12;
            }
            else bus.Next[0] = 0x12;
        }

        using var reference = Create(left, false);
        using var native = Create(right, true);
        Compare(reference, native, 31);
        Assert.Equal(1, right.Switches);
        Assert.Equal(0x1234, native.Context.bc.Word);
        Assert.Equal((entry + 5) & 0xffff, native.ProgramCounterWord);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(15, 1, 0)]
    [InlineData(15, 3, 2)]
    [InlineData(1, 1, 2)]
    [InlineData(1, 7, 2)]
    public void HaltMatchesEveryDeadlineAndFetchAfterRamChanges(int multiplier, int ratio, int shift)
    {
        BankBus left = new(true), right = new(true);
        left.WriteMemory(0, 0x76);
        right.WriteMemory(0, 0x76);
        using var reference = new CpuZ80<BankBus>(left, static _ => 0xff, clockMultiplier: multiplier);
        using var native = new CpuZ80<BankBus>(right, static _ => 0xff, clockMultiplier: multiplier) { UseDynarec = true };
        foreach (var cpu in new[] { reference, native })
        {
            cpu.Reset();
            cpu.SetCycleRatio((uint)ratio, shift);
        }
        uint period = (uint)(4 * multiplier * ratio >> shift);
        foreach (uint deadline in new uint[] { 1, period, period + 1, period * 127, period * 256 + 1, period * 1025 - 1 })
        {
            Compare(reference, native, deadline);
            uint count = (deadline - 1) / period + 1;
            Assert.Equal(count * period, native.Cycles);
            Assert.Equal((byte)count, native.Context.r);
            Assert.Equal(0x76, native.LastFetch);
            Assert.Equal(0, native.ProgramCounterWord);
        }

        // NMI must resume after HALT, with the original PC saved on the stack.
        reference.SetNmiLine(1);
        native.SetNmiLine(1);
        Assert.Equal(0x66, native.ProgramCounterWord);
        Assert.Equal(1, right.ReadMemory(0xfffe));
        Assert.Equal(left.ReadMemory(0xffff), right.ReadMemory(0xffff));
        reference.Reset();
        native.Reset();
        foreach (var bus in new[] { left, right })
        {
            bus.WriteMemory(0, 0x3e);
            bus.WriteMemory(1, 0x5a);
        }
        Compare(reference, native, reference.Cycles + 1);
        Assert.Equal(0x5a, native.Context.af.High);
        Assert.Equal(2, native.ProgramCounterWord);
    }

    [Fact]
    public void HaltAfterEiTakesPendingInterruptBeforeRepeating()
    {
        BankBus left = new(true), right = new(true);
        foreach (var bus in new[] { left, right })
        {
            // EI, HALT. IRQ is inhibited only until the first HALT finishes.
            bus.WriteMemory(0, 0xfb);
            bus.WriteMemory(1, 0x76);
            bus.WriteMemory(0x38, 0x76);
        }
        using var reference = Create(left, false);
        using var native = Create(right, true);
        reference.SetIrqLine(1);
        native.SetIrqLine(1);
        Compare(reference, native, 2048);
        Assert.Equal(0x38, native.ProgramCounterWord);
        Assert.Equal(2, right.ReadMemory(0xfffe));
        Assert.Equal(left.ReadMemory(0xffff), right.ReadMemory(0xffff));
    }

    [Fact]
    public void PrefixedOpcodeChangedInsideLinkedLoopResumesAfterTheLiveFetch()
    {
        BankBus left = new(true), right = new(true);
        foreach (var bus in new[] { left, right })
        {
            // LD B,2 / LD IX,0040h / DEC B / JP NZ,2 / HALT
            new byte[] { 0x06, 2, 0xdd, 0x21, 0x40, 0, 0x05, 0xc2, 2, 0, 0x76 }.CopyTo(bus.ReadMap[0].Span);
            bus.WriteMemory(0x40, 0xcd);
            bus.WriteMemory(0x41, 0xab);
        }
        using var reference = Create(left, false);
        using var native = Create(right, true);
        Compare(reference, native, 35);
        Assert.Equal(2, native.ProgramCounterWord);
        Assert.Equal(0x0040, native.Context.ix.Word);
        // Même préfixe et même adresse, mais LD IX,(0040h) au second tour.
        left.WriteMemory(3, 0x2a);
        right.WriteMemory(3, 0x2a);
        Compare(reference, native, 36);
        Assert.Equal(0xabcd, native.Context.ix.Word);
        Assert.Equal(6, native.ProgramCounterWord);
        Compare(reference, native, 69);
        Assert.Equal(10, native.ProgramCounterWord);
        Assert.True(native.NativeBlockEntryCount > 0);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void RelativeLoopReadsTheCurrentDisplacement(bool versioned, bool djnz)
    {
        BankBus left = new(versioned), right = new(versioned);
        // XOR A, LD B,4, INC A, (DJNZ ou DEC B et JR NZ), HALT, INC A, HALT.
        byte[] code = djnz
            ? [0xaf, 0x06, 4, 0x3c, 0x10, 0xfd, 0x76, 0x3c, 0x76]
            : [0xaf, 0x06, 4, 0x3c, 0x05, 0x20, 0xfc, 0x76, 0x3c, 0x76];
        foreach (var bus in new[] { left, right }) code.CopyTo(bus.ReadMap[0].Span);
        using var reference = Create(left, false);
        using var native = Create(right, true);
        Compare(reference, native, djnz ? 28u : 31u);
        Assert.Equal(3, native.ProgramCounterWord);
        left.WriteMemory(code.Length - 4, 1);
        right.WriteMemory(code.Length - 4, 1);
        Compare(reference, native, 90);
        Assert.Equal(3, native.Context.af.High);
        Assert.Equal(code.Length - 1, native.ProgramCounterWord);
    }

    [Theory]
    [InlineData(0xdd)]
    [InlineData(0xfd)]
    public void PrefixAndRelativeTargetWrapAtEndOfAddressSpace(int prefix)
    {
        BankBus left = new(true), right = new(true);
        foreach (var bus in new[] { left, right })
        {
            new byte[] { 0xc3, 0xfc, 0xff }.CopyTo(bus.ReadMap[0].Span);
            new byte[] { 0x3c, (byte)prefix, 0x18, 0xfc }.CopyTo(bus.ReadMap[63].Span[1020..]);
        }
        using var reference = Create(left, false);
        using var native = Create(right, true);
        foreach (uint deadline in new uint[] { 10, 14, 15, 97, 301 }) Compare(reference, native, deadline);
        Assert.InRange(native.ProgramCounterWord, 0xfffc, 0xfffd);
        Assert.True(native.NativeBlockEntryCount > 0);
    }

    [Fact]
    public void BlockTransferRetainsItsDeadlineAndExitsAfterTheLastByte()
    {
        BankBus left = new(true), right = new(true);
        foreach (var bus in new[] { left, right })
        {
            // LD HL,0400h, LD DE,0800h, LD BC,4, LDIR, HALT
            new byte[] { 0x21, 0, 4, 0x11, 0, 8, 0x01, 4, 0, 0xed, 0xb0, 0x76 }.CopyTo(bus.ReadMap[0].Span);
            new byte[] { 1, 2, 3, 4 }.CopyTo(bus.ReadMap[1].Span);
        }
        using var reference = Create(left, false);
        using var native = Create(right, true);
        Compare(reference, native, 51);
        Assert.Equal(9, native.ProgramCounterWord);
        Assert.Equal(new byte[] { 1, 0, 0, 0 }, right.ReadMap[2].Span[..4].ToArray());
        Compare(reference, native, 109);
        Assert.Equal(11, native.ProgramCounterWord);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, right.ReadMap[2].Span[..4].ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConditionalJumpReadsLiveTargetAndPreservesPrefixedFallthrough(bool redirect)
    {
        BankBus left = new(true), right = new(true);
        foreach (var bus in new[] { left, right })
        {
            // XOR A, LD B,4, INC A, DEC B, JP NZ,3, NEG, HALT, INC A, HALT
            new byte[] { 0xaf, 0x06, 4, 0x3c, 0x05, 0xc2, 3, 0, 0xed, 0x44, 0x76, 0x3c, 0x76 }.CopyTo(bus.ReadMap[0].Span);
        }
        var reference = Create(left, false);
        try
        {
            var native = Create(right, true);
            try
            {
                Compare(reference, native, 29);
                if (redirect) left.WriteMemory(6, 11);
                if (redirect) right.WriteMemory(6, 11);
                Compare(reference, native, 47);
                Compare(reference, native, 95);
                Assert.Equal(redirect ? 3 : 252, native.Context.af.High);
            }
            finally { native.Dispose(); }
        }
        finally { reference.Dispose(); }
    }
}
