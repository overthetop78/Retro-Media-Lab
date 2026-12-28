using RetroMediaLab.Chips.CPU.Motorola.M68000;

namespace RetroMediaLab.Chips.Tests.CPU.Motorola.M68000;

public sealed class C68kDynarecCacheTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NextWordIsLatchedAfterIoAndOnlyWhileBudgetRemains(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        byte[] code = new byte[6];
        BitConverter.TryWriteBytes(code, (ushort)0x7003); // MOVEQ #3,D0
        BitConverter.TryWriteBytes(code.AsSpan(2), (ushort)0x3010); // MOVE.W (A0),D0
        BitConverter.TryWriteBytes(code.AsSpan(4), (ushort)0x7005);
        cpu.SetFetch(0x10000, 0x1ffff, code);
        cpu.SetAddressRegister(0, 0x1200);
        List<(uint Address, int Left)> reads = [];
        cpu.SetReadWord(address =>
        {
            reads.Add((address, cpu.GetCyclesRemaining()));
            BitConverter.TryWriteBytes(code.AsSpan(4), (ushort)0x7007);
            return 0x2222;
        });
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(16, cpu.Execute(13));
        Assert.Equal(0x10006u, cpu.GetProgramCounter());
        Assert.Equal(7u, cpu.GetDataRegister(0));
        Assert.Equal(new[] { (0x1200u, 9) }, reads);
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(12, cpu.Execute(12));
        Assert.Equal(0x10004u, cpu.GetProgramCounter());
        Assert.Equal(0x2222u, cpu.GetDataRegister(0));
        Assert.Equal(new[] { (0x1200u, 9), (0x1200u, 8) }, reads);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InterruptDuringDataReadUsesTheFollowingPcBeforeAnotherFetch(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        List<int> interrupts = [];
        List<uint> reads = [];
        List<(uint, uint)> stack = [];
        cpu.Initialize(level => { interrupts.Add(level); return 31; });
        cpu.SetStatusRegister(0x2000);
        cpu.SetSupervisorStackPointer(0x9000);
        cpu.SetAddressRegister(0, 0x1200);
        cpu.SetReadWord(address =>
        {
            reads.Add(address);
            if (address == 0x1200) cpu.SetInterruptLevel(7);
            return address switch
            {
                0x10000 => 0x7003,
                0x10002 => 0x3010,
                0x1200 => 0x2222,
                124 => 2,
                126 => 0,
                _ => throw new InvalidOperationException()
            };
        });
        cpu.SetWriteWord((address, value) => stack.Add((address, value)));
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(56, cpu.Execute(16));
        Assert.Equal(0x20000u, cpu.GetProgramCounter());
        Assert.Equal(0x2222u, cpu.GetDataRegister(0));
        Assert.Equal(new[] { 7 }, interrupts);
        Assert.Equal(new uint[] { 0x10000, 0x10002, 0x1200, 124, 126 }, reads);
        Assert.Contains((0x8ffcu, 1u), stack);
        Assert.Contains((0x8ffeu, 4u), stack);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReusedMoveReadsCurrentBankAndExtension(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        byte[] first = new byte[4], second = new byte[4];
        cpu.SetFetch(0x10000, 0x1ffff, first);
        cpu.SetFetch(0x20000, 0x2ffff, second);
        cpu.SetReadWord(_ => throw new InvalidOperationException());
        void Move(uint pc, byte[] memory, ushort value)
        {
            BitConverter.TryWriteBytes(memory, (ushort)0x303c); // MOVE.W #imm,D0
            BitConverter.TryWriteBytes(memory.AsSpan(2), value);
            cpu.SetProgramCounter(pc);
            Assert.Equal(8, cpu.Execute(1));
            Assert.Equal(pc + 4, cpu.GetProgramCounter());
            Assert.Equal((uint)value, cpu.GetDataRegister(0));
        }

        Move(0x10000, first, 123);
        Move(0x20000, second, 456);
        Move(0x10000, first, 789);
        BitConverter.TryWriteBytes(first, (ushort)0x7007); // MOVEQ #7,D0
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(4, cpu.Execute(1));
        Assert.Equal(0x10002u, cpu.GetProgramCounter());
        Assert.Equal(7u, cpu.GetDataRegister(0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExternalFetchIsNotRepeatedOnTranslationOrReuse(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        List<uint> reads = [];
        cpu.SetReadWord(address => { reads.Add(address); return 0x7003; });
        cpu.SetProgramCounter(0x10080);
        Assert.Equal(12, cpu.Execute(12));
        Assert.Equal(new uint[] { 0x10080, 0x10082, 0x10084 }, reads);
        Assert.Equal(0x10086u, cpu.GetProgramCounter());
        Assert.Equal(3u, cpu.GetDataRegister(0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LongDataReadWrapsEachWordAndReadsCurrentRam(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        byte[] code = new byte[2];
        BitConverter.TryWriteBytes(code, (ushort)0x2010); // MOVE.L (A0),D0
        cpu.SetFetch(0x10000, 0x1ffff, code);
        ushort[] ram = new ushort[128];
        ram[127] = 0x1234;
        ram[0] = 0x5678;
        List<uint> reads = [];
        cpu.SetReadWord(address =>
        {
            reads.Add(address);
            return ram[(address & 255) >> 1];
        });
        cpu.SetAddressRegister(0, 254);
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(12, cpu.Execute(1));
        Assert.Equal(0x12345678u, cpu.GetDataRegister(0));
        Assert.Equal(new uint[] { 254, 256 }, reads);
        reads.Clear();
        ram[127] = 0xabcd;
        ram[0] = 0xef01;
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(12, cpu.Execute(1));
        Assert.Equal(0xabcdef01u, cpu.GetDataRegister(0));
        Assert.Equal(new uint[] { 254, 256 }, reads);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 254)]
    [InlineData(true, 254)]
    [InlineData(false, 255)]
    [InlineData(true, 255)]
    [InlineData(false, 508)]
    [InlineData(true, 508)]
    [InlineData(false, 510)]
    [InlineData(true, 510)]
    [InlineData(false, 512)]
    [InlineData(true, 512)]
    public void ReadWindowFollowsMirrorBoundariesAndCurrentBacking(bool native, uint address)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        byte[] code = new byte[2];
        BitConverter.TryWriteBytes(code, (ushort)0x2010);
        cpu.SetFetch(0x10000, 0x1ffff, code);
        byte[] memory = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        cpu.ReadWindowProvider = () => new M68000ReadWindow(0, 512, memory, 255, false);
        int reads = 0;
        uint Word(uint at) => at < 512
            ? (uint)(memory[at & 255] << 8 | memory[(at + 1) & 255]) : 0xdead;
        cpu.SetReadWord(at => { reads++; return Word(at); });
        void Execute()
        {
            reads = 0;
            uint expected = Word(address) << 16 | Word(address + 2);
            cpu.SetAddressRegister(0, address);
            cpu.SetProgramCounter(0x10000);
            Assert.Equal(12, cpu.Execute(1));
            Assert.Equal(expected, cpu.GetDataRegister(0));
            Assert.Equal(native && address <= 508 && (address & 1) == 0 ? 0 : 2, reads);
        }
        Execute();
        memory = memory.Select(x => (byte)(x ^ 0x55)).ToArray();
        Execute();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadWindowChangedByIoIsNotReusedDuringTheSameSlice(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        byte[] code = new byte[4];
        BitConverter.TryWriteBytes(code, (ushort)0x3010);
        BitConverter.TryWriteBytes(code.AsSpan(2), (ushort)0x2211);
        cpu.SetFetch(0x10000, 0x1ffff, code);
        byte[] first = [0x12,0x34,0x56,0x78], second = [0xab,0xcd,0xef,0x01];
        byte[] current = first;
        cpu.ReadWindowProvider = () => new M68000ReadWindow(0x1200,4,current,3,false);
        List<uint> reads = [];
        cpu.SetReadWord(at =>
        {
            reads.Add(at);
            if (at == 0x2000) { current = second; return 0x1111; }
            uint offset = at - 0x1200;
            return (uint)(current[offset] << 8 | current[offset+1]);
        });
        cpu.SetAddressRegister(0,0x2000);
        cpu.SetAddressRegister(1,0x1200);
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(20,cpu.Execute(20));
        Assert.Equal(0xabcdef01u,cpu.GetDataRegister(1));
        Assert.Equal(new uint[]{0x2000,0x1200,0x1202},reads);
        reads.Clear();
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(20,cpu.Execute(20));
        Assert.Equal(0xabcdef01u,cpu.GetDataRegister(1));
        Assert.Equal(native ? new uint[]{0x2000} : new uint[]{0x2000,0x1200,0x1202},reads);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadWindowPreservesWordSwappedBacking(bool native)
    {
        using var cpu = new C68k { UseDynarec = native };
        cpu.Initialize(null);
        byte[] code = new byte[2], memory = new byte[4];
        BitConverter.TryWriteBytes(code,(ushort)0x2010);
        BitConverter.TryWriteBytes(memory,(ushort)0x1234);
        BitConverter.TryWriteBytes(memory.AsSpan(2),(ushort)0x5678);
        cpu.SetFetch(0x10000,0x1ffff,code);
        cpu.ReadWindowProvider = () => new M68000ReadWindow(0x1200,4,memory,3,true);
        int reads=0;
        cpu.SetReadWord(at => { reads++; return BitConverter.ToUInt16(memory,(int)(at-0x1200)); });
        cpu.SetAddressRegister(0,0x1200);
        cpu.SetProgramCounter(0x10000);
        Assert.Equal(12,cpu.Execute(1));
        Assert.Equal(0x12345678u,cpu.GetDataRegister(0));
        Assert.Equal(native?0:2,reads);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadWindowAndCallbackInstancesKeepSeparateCompiledVariants(bool windowFirst)
    {
        using var mapped = new C68k { UseDynarec = true };
        using var ordinary = new C68k { UseDynarec = true };
        mapped.Initialize(null);
        ordinary.Initialize(null);
        byte[] code = new byte[2], memory = [0x12, 0x34, 0x56, 0x78];
        BitConverter.TryWriteBytes(code, (ushort)0x2010);
        mapped.ReadWindowProvider = () => new M68000ReadWindow(0x1200,4,memory,3,false);
        int reads=0;
        ordinary.SetReadWord(at => { reads++; return at == 0x1200 ? 0xabcdu : 0xef01u; });
        mapped.SetReadWord(_ => throw new InvalidOperationException());
        foreach(var cpu in new[]{mapped,ordinary})
        {
            cpu.SetFetch(0x10000,0x1ffff,code);
            cpu.SetAddressRegister(0,0x1200);
        }
        foreach(var cpu in windowFirst ? new[]{mapped,ordinary,mapped,ordinary} : new[]{ordinary,mapped,ordinary,mapped})
        {
            cpu.SetProgramCounter(0x10000);
            Assert.Equal(12,cpu.Execute(1));
            Assert.Equal(ReferenceEquals(cpu,mapped)?0x12345678u:0xabcdef01u,cpu.GetDataRegister(0));
        }
        Assert.Equal(4,reads);
    }
}
