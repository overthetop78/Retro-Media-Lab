using System.Runtime.InteropServices;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class DreamcastMemoryTests
{
    [Fact]
    public void FastTlbPrivateEntriesAtSameVpnRemainDistinct()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10001, Data = 0x0C001110 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x10002, Data = 0x0C002110 };
        synchronize(0);
        synchronize(1);
        foreach (uint asid in new uint[] { 1, 2, 1, 2 })
        {
            memory.CacheRegisters.PageTableEntryHigh = asid;
            Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint physical));
            Assert.Equal(0x0C000004u + asid * 0x1000, physical);
        }
        mmu.UnifiedTlb[0].Data &= ~0x100u;
        synchronize(0);
        memory.CacheRegisters.PageTableEntryHigh = 2;
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint remaining));
        Assert.Equal(0x0C002004u, remaining);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public unsafe void FastTlbSupervisorOverrideRequiresSvAndMd(bool supervisor, bool sv, bool expected)
    {
        var memory = new Sh4AddressSpace();
        var context = memory.RecompilerContext;
        var mmu = context.Mmu;
        void* storage = NativeMemory.AllocZeroed((nuint)sizeof(Sh4ContextData));
        context.BindNativeAddress((nuint)storage);
        try
        {
            context.Status.MD = supervisor;
            memory.CacheRegisters.MmuControl = sv ? 0x100u : 0u;
            memory.CacheRegisters.PageTableEntryHigh = 2;
            var entry = new Sh4TlbEntry { Address = 0x10001, Data = 0x0C001110 };
            Assert.Equal(expected, mmu.Match(0x10000, entry));
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
                .CreateDelegate<Func<int, bool>>(mmu);
            var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
                .CreateDelegate<Func<uint, int>>(mmu);
            mmu.UnifiedTlb[0] = entry;
            synchronize(0);
            Assert.Equal(expected, find(0x10000) >= 0);
        }
        finally
        {
            context.BindNativeAddress(0);
            NativeMemory.Free(storage);
        }
    }

    [Fact]
    public void FastTlbSharedEntryRemainsVisibleUnderAnotherAsid()
    {
        var memory = new Sh4AddressSpace();
        var mmu = memory.RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10001, Data = 0x0C001112 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x20002, Data = 0x0C002110 };
        synchronize(0);
        synchronize(1);
        memory.CacheRegisters.PageTableEntryHigh = 2;
        Assert.True(find(0x10000) >= 0);
        Assert.True(find(0x20000) >= 0);
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x20004, out _, out uint privateAddress));
        Assert.Equal(0x0C002004u, privateAddress);
        memory.CacheRegisters.PageTableEntryHigh = 3;
        Assert.True(find(0x10000) >= 0);
        Assert.Equal(-1, find(0x20000));
        Assert.Equal(Sh4MmuError.None, mmu.LookupFull(0x10004, out _, out uint sharedAddress));
        Assert.Equal(0x0C001004u, sharedAddress);
    }

    [Fact]
    public void FastTlbRepeatedReplacementReusesCacheStorage()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        for (int i = 0; i < 65538; i++)
        {
            uint page = (i & 1) == 0 ? 0x10000u : 0x30000u;
            mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = page, Data = 0x0C001110 };
            synchronize(0);
            Assert.True(find(page) >= 0);
            Assert.Equal(-1, find(page ^ 0x20000u));
        }
        Assert.Equal(1, (int)typeof(Sh4Mmu).GetField("_fullTableSize", flags)!.GetValue(mmu)!);
    }

    [Fact]
    public void FastTlbRestoreDiscardsDerivedTranslations()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001110 };
        synchronize(0);
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Serialize(writer);
        mmu.UnifiedTlb[0].Address = 0x30000;
        synchronize(0);
        pages[0x30] = 0x0C001000;
        state.Position = 0;
        using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, leaveOpen: true))
            mmu.Deserialize(reader, 856);
        Assert.Equal(state.Length, state.Position);
        Assert.Equal(0x10000u, mmu.UnifiedTlb[0].Address);
        Assert.Equal(-1, find(0x30000));
        Assert.Equal(0u, pages[0x30]);
        synchronize(0);
        Assert.True(find(0x10000) >= 0);
    }

    [Fact]
    public void FastTlbReplacementClearsBothNativeRangesAndPreservesNeighbor()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var pages = (uint[])typeof(Sh4Mmu).GetField("_addressLookupTable", flags)!.GetValue(mmu)!;
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C000180 };
        synchronize(0);
        Array.Fill(pages, 0x0C000000u, 0x10, 0x31);
        mmu.UnifiedTlb[0].Address = 0x30000;
        synchronize(0);
        Assert.All(pages[0x10..0x20], value => Assert.Equal(0u, value));
        Assert.All(pages[0x30..0x40], value => Assert.Equal(0u, value));
        Assert.Equal(0x0C000000u, pages[0x40]);
        Array.Fill(pages, 0x0C000000u, 0x30, 0x10);
        mmu.UnifiedTlb[0].Data &= ~0x100u;
        synchronize(0);
        Assert.All(pages[0x30..0x40], value => Assert.Equal(0u, value));
        Assert.Equal(0x0C000000u, pages[0x40]);
    }

    [Fact]
    public void FastTlbReplacementRemovesOldIdentityAndRejectsInvalidEntries()
    {
        var mmu = new Sh4AddressSpace().RecompilerContext.Mmu;
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var synchronize = typeof(Sh4Mmu).GetMethod("SynchronizeUnifiedFast", flags)!
            .CreateDelegate<Func<int, bool>>(mmu);
        var find = typeof(Sh4Mmu).GetMethod("FindEntry", flags)!
            .CreateDelegate<Func<uint, int>>(mmu);
        mmu.UnifiedTlb[0] = new Sh4TlbEntry { Address = 0x10000, Data = 0x0C001110 };
        mmu.UnifiedTlb[1] = new Sh4TlbEntry { Address = 0x20000, Data = 0x0C002110 };
        synchronize(0);
        synchronize(1);
        Assert.True(find(0x10000) >= 0);
        Assert.True(find(0x20000) >= 0);
        mmu.UnifiedTlb[0].Address = 0x30000;
        synchronize(0);
        Assert.Equal(-1, find(0x10000));
        Assert.True(find(0x30000) >= 0);
        Assert.True(find(0x20000) >= 0);
        mmu.UnifiedTlb[0].Data &= ~0x100u;
        synchronize(0);
        Assert.Equal(-1, find(0x30000));
        Assert.True(find(0x20000) >= 0);
    }

    [Fact]
    public unsafe void Arm7PendingFiqIsTakenOnlyWhenTheNextFetchIsDue()
    {
        var run = typeof(Arm7Di).GetMethod("RunInterpreter",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .CreateDelegate<Action<uint>>();
        var registers = Arm7Di.Reg.ToArray();
        var previous = (Arm7Di.Enabled, Arm7Di.Arm7ClockTicks, Arm7Di.ArmMode,
            Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable);
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldMask = platform.AramMask;
        bool ownsRam = AicaInterface.Ram == null;
        if (ownsRam)
            AicaInterface.RamRegion.Allocate(4096);
        platform.AramMask = 4095;
        uint first = AicaArmMemory.ReadMemory<uint>(0x100);
        uint vector = AicaArmMemory.ReadMemory<uint>(0x1C);
        uint branch = AicaArmMemory.ReadMemory<uint>(0x20);
        uint store = AicaArmMemory.ReadMemory<uint>(0x28);
        uint swi = AicaArmMemory.ReadMemory<uint>(0x2C);
        var irqState = (AicaArmMemory.E68kOutput, AicaArmMemory.AicaInterrupt);
        try
        {
            Arm7Di.Reg.Clear();
            Arm7Di.Enabled = true;
            Arm7Di.ArmMode = 0x10;
            Arm7Di.ArmFiqEnable = true;
            Arm7Di.ArmNextPC = 0x100;
            Arm7Di.Arm7ClockTicks = 0;
            AicaArmMemory.WriteMemory(0x100, 0x03A00001u); // MOVEQ r0,#1 with Z clear
            AicaArmMemory.WriteMemory(0x1C, 0xE1A0100Fu); // MOV r1,pc

            run(1);
            Assert.Equal(0u, Arm7Di.Reg[0].I);
            Assert.Equal(0x104u, Arm7Di.ArmNextPC);
            Assert.Equal(5, Arm7Di.Arm7ClockTicks);

            Arm7Di.Reg[(int)Arm7Register.INTR_PEND].I = 1;
            run(5);
            Assert.Equal(0, Arm7Di.Arm7ClockTicks);
            Assert.Equal(0x10, Arm7Di.ArmMode);
            Assert.Equal(0x104u, Arm7Di.ArmNextPC);

            run(1);
            Assert.Equal(0x11, Arm7Di.ArmMode);
            Assert.Equal(0x108u, Arm7Di.Reg[14].I);
            Assert.Equal(0x24u, Arm7Di.Reg[1].I);
            Assert.Equal(0x20u, Arm7Di.ArmNextPC);
            Assert.Equal(5, Arm7Di.Arm7ClockTicks);
            AicaArmMemory.WriteMemory(0x20, 0xEA000000u); // B 0x28
            AicaArmMemory.WriteMemory(0x2C, 0xEF000000u); // SWI 0
            AicaArmMemory.WriteMemory(0x28, 0xE5823000u); // STR r3,[r2]
            Arm7Di.Reg[2].I = 0x802D04; // AICA interrupt acknowledge
            Arm7Di.Reg[3].I = 1;
            AicaArmMemory.AicaInterrupt = false;
            AicaArmMemory.E68kOutput = true;
            run(6);
            Assert.Equal(0x28u, Arm7Di.ArmNextPC);
            Assert.Equal(8, Arm7Di.Arm7ClockTicks);
            run(8);
            Assert.True(AicaArmMemory.E68kOutput);
            Assert.Equal(0x28u, Arm7Di.ArmNextPC);
            run(1);
            Assert.False(AicaArmMemory.E68kOutput);
            Assert.Equal(0x2Cu, Arm7Di.ArmNextPC);
            Assert.Equal(8, Arm7Di.Arm7ClockTicks);
            run(9);
            Assert.Equal(0x13, Arm7Di.ArmMode);
            Assert.Equal(8u, Arm7Di.ArmNextPC);
            Assert.Equal(8, Arm7Di.Arm7ClockTicks);
        }
        finally
        {
            AicaArmMemory.WriteMemory(0x100, first);
            AicaArmMemory.WriteMemory(0x1C, vector);
            AicaArmMemory.WriteMemory(0x20, branch);
            AicaArmMemory.WriteMemory(0x2C, swi);
            AicaArmMemory.WriteMemory(0x28, store);
            (AicaArmMemory.E68kOutput, AicaArmMemory.AicaInterrupt) = irqState;
            platform.AramMask = oldMask;
            if (ownsRam)
                AicaInterface.RamRegion.Free();
            registers.AsSpan().CopyTo(Arm7Di.Reg);
            (Arm7Di.Enabled, Arm7Di.Arm7ClockTicks, Arm7Di.ArmMode,
                Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable) = previous;
        }
    }

    [Theory]
    [InlineData(0xE1B00061u, false, 1u, true, 6u)]
    [InlineData(0xE1B00061u, true, 0x80000001u, true, 6u)]
    [InlineData(0xE1B0021Fu, false, 0x208u, false, 7u)]
    public void Arm7MovsReadsCarryAndPipelinePc(uint opcode, bool carryIn, uint expected, bool carryOut, uint cycles)
    {
        var before = Arm7Di.Reg.ToArray();
        try
        {
            Arm7Di.Reg[1].I = 3;
            Arm7Di.Reg[2].I = 1;
            Arm7Di.Reg[15].I = 0x100;
            Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C = carryIn;
            uint ticks = Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I;
            Arm7Di.Interpret(opcode);
            Assert.Equal(expected, Arm7Di.Reg[0].I);
            Assert.Equal(carryOut, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C);
            Assert.Equal(unchecked(ticks - cycles), Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I);
        }
        finally
        {
            before.AsSpan().CopyTo(Arm7Di.Reg);
        }
    }

    [Theory]
    [InlineData(0, 0, true, 0x80000001u, true)]
    [InlineData(0, 1, false, 2u, true)]
    [InlineData(0, 31, false, 0x80000000u, false)]
    [InlineData(0, 32, false, 0u, true)]
    [InlineData(0, 33, true, 0u, false)]
    [InlineData(1, 32, false, 0u, true)]
    [InlineData(2, 255, false, uint.MaxValue, true)]
    [InlineData(3, 32, false, 0x80000001u, true)]
    [InlineData(3, 33, false, 0xC0000000u, true)]
    public void Arm7MovsRegisterShift(int type, int amount, bool carryIn, uint expected, bool carryOut)
    {
        var previous = Arm7Di.Reg.ToArray();
        try
        {
            Arm7Di.Reg[1].I = 0x80000001;
            Arm7Di.Reg[2].I = (uint)amount;
            Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C = carryIn;
            uint ticks = Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I;
            Arm7Di.Interpret(0xE1B00211u | ((uint)type << 5));
            Assert.Equal(expected, Arm7Di.Reg[0].I);
            Assert.Equal(carryOut, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.C);
            Assert.Equal(expected == 0, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.Z);
            Assert.Equal((int)expected < 0, Arm7Di.Reg[(int)Arm7Register.RN_PSR_FLAGS].FLG.N);
            Assert.Equal(unchecked(ticks - 7), Arm7Di.Reg[(int)Arm7Register.CYCL_CNT].I);
            Assert.Equal(0x80000001u, Arm7Di.Reg[1].I);
            Assert.Equal((uint)amount, Arm7Di.Reg[2].I);
        }
        finally
        {
            previous.AsSpan().CopyTo(Arm7Di.Reg);
        }
    }

    [Theory]
    [InlineData(0, 0x11)]
    [InlineData(1, 0x11)]
    [InlineData(2, 0x11)]
    [InlineData(3, 0x11)]
    [InlineData(0, 0x12)]
    [InlineData(1, 0x12)]
    [InlineData(2, 0x12)]
    [InlineData(3, 0x12)]
    [InlineData(0, 0x13)]
    [InlineData(1, 0x13)]
    [InlineData(2, 0x13)]
    [InlineData(3, 0x13)]
    public unsafe void Arm7LdmWithPcRestoresUserStatusAndBank(int addressing, int mode)
    {
        const uint baseAddress = 0x100;
        const uint savedStatus = 0xA0000090;
        bool increment = (addressing & 1) != 0;
        bool before = (addressing & 2) != 0;
        uint first = increment ? baseAddress : baseAddress - 8;
        if (increment == before)
            first += 4;

        var registers = Arm7Di.Reg.ToArray();
        var previous = (Arm7Di.ArmMode, Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable);
        var platform = Sh4DreamcastRuntime.Platform;
        uint oldMask = platform.AramMask;
        bool ownsRam = AicaInterface.Ram == null;
        if (ownsRam)
            AicaInterface.RamRegion.Allocate(4096);
        platform.AramMask = 4095;
        uint firstWord = AicaArmMemory.ReadMemory<uint>(first);
        uint secondWord = AicaArmMemory.ReadMemory<uint>(first + 4);
        try
        {
            Arm7Di.ArmMode = mode;
            Arm7Di.Reg[1].I = baseAddress;
            Arm7Di.Reg[13].I = 0x200;
            Arm7Di.Reg[(int)Arm7Register.R13_USR].I = 0x304;
            Arm7Di.Reg[(int)Arm7Register.RN_SPSR].I = savedStatus;
            AicaArmMemory.WriteMemory(first, 0x12345678u);
            AicaArmMemory.WriteMemory(first + 4, 0x407u);

            Arm7Di.Interpret(0xE8718001u | ((uint)addressing << 23));

            Assert.Equal(0x12345678u, Arm7Di.Reg[0].I);
            Assert.Equal(increment ? baseAddress + 8 : baseAddress - 8, Arm7Di.Reg[1].I);
            Assert.Equal(0x404u, Arm7Di.ArmNextPC);
            Assert.Equal(0x408u, Arm7Di.Reg[15].I);
            Assert.Equal(0x10, Arm7Di.ArmMode);
            Assert.Equal(savedStatus, Arm7Di.Reg[(int)Arm7Register.RN_CPSR].I);
            Assert.False(Arm7Di.ArmIrqEnable);
            Assert.True(Arm7Di.ArmFiqEnable);
            Assert.Equal(0x304u, Arm7Di.Reg[13].I);
        }
        finally
        {
            AicaArmMemory.WriteMemory(first, firstWord);
            AicaArmMemory.WriteMemory(first + 4, secondWord);
            platform.AramMask = oldMask;
            if (ownsRam)
                AicaInterface.RamRegion.Free();
            registers.AsSpan().CopyTo(Arm7Di.Reg);
            (Arm7Di.ArmMode, Arm7Di.ArmIrqEnable, Arm7Di.ArmFiqEnable) = previous;
        }
    }

    [Fact]
    public void Sh4OpcodeCyclePenaltiesFollowMmuAndExecutionUnitTransitions()
    {
        const ushort load = 0x6002;
        const ushort nop = 0x0009;
        const ushort div0u = 0x0019;
        const ushort sleep = 0x001B;
        var context = new Sh4AddressSpace().RecompilerContext;
        var enabled = typeof(Sh4Mmu).GetProperty(nameof(Sh4Mmu.Enabled),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var cycles = new Sh4Cycles();
        cycles.Initialize(context);

        int[] penalties = new int[5];
        bool[] mmuStates = [false, true, false, true, false];
        for (int i = 0; i < penalties.Length; i++)
        {
            enabled.SetValue(context.Mmu, mmuStates[i]);
            penalties[i] = cycles.CountCycles(load);
        }
        Assert.Equal(new[] { 3, 6, 3, 1, 1 }, penalties);

        cycles.Reset();
        ushort[] sequence = [nop, div0u, div0u, sleep, nop, nop, sleep];
        Assert.Equal(new[] { 1, 0, 1, 4, 1, 0, 4 }, sequence.Select(cycles.CountCycles));
    }

    [Fact]
    public void Sh4FloatingPointDefaultsAreAppliedIndependentlyOnEachThread()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return;

        const uint roundingMask = 0x300;
        uint originalMode = ControlFloatingPoint(0, 0);
        uint workerMode = roundingMask;
        var thread = new Thread(() =>
        {
            uint workerOriginal = ControlFloatingPoint(0, 0);
            try
            {
                ControlFloatingPoint(roundingMask, roundingMask);
                Sh4Context.SetDefaultRoundingMode();
                workerMode = ControlFloatingPoint(0, 0) & roundingMask;
            }
            finally
            {
                ControlFloatingPoint(workerOriginal, roundingMask);
            }
        });

        try
        {
            Sh4Context.SetDefaultRoundingMode();
            thread.Start();
            thread.Join();
            Assert.Equal(0u, workerMode);
        }
        finally
        {
            if (thread.IsAlive)
                thread.Join();
            ControlFloatingPoint(originalMode, roundingMask);
        }
    }

    [DllImport("ucrtbase.dll", EntryPoint = "_controlfp", CallingConvention = CallingConvention.Cdecl)]
    private static extern uint ControlFloatingPoint(uint value, uint mask);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DmaContinuesThroughRamMirrorAtEitherEndOfTheCopy(bool mirroredSource)
    {
        const uint ramSize = 16 * 1024 * 1024;
        const uint vramSize = 8 * 1024 * 1024;
        const uint aramSize = 2 * 1024 * 1024;
        const uint mirror = 0x0CFFFFFC;
        const uint contiguous = 0x0C001000;
        var platform = Sh4DreamcastRuntime.Platform;
        var previous = (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
            platform.AramSize, platform.AramMask);
        var memory = Sh4DreamcastRuntime.AddressSpace;
        try
        {
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) =
                (ramSize, ramSize - 1, vramSize, vramSize - 1, aramSize, aramSize - 1);
            memory.ReserveAddressSpace();
            memory.InitializeMappings();
            memory.InitializeAddressMap();
            memory.MapBlockMirror(memory.RamBuffer, 0x0C, 0x0F, ramSize);
            uint source = mirroredSource ? mirror : contiguous;
            uint destination = mirroredSource ? contiguous : mirror;
            memory.Write32WithoutMmu(source, 0x12345678);
            memory.Write32WithoutMmu(source + 4, 0xABCDEF01);
            memory.Write32WithoutMmu(destination - 4, 0x11223344);
            memory.Write32WithoutMmu(destination + 8, 0x55667788);

            memory.CopyBlockWithoutMmu(destination, source, 8);

            Assert.Equal(0x12345678u, memory.Read32WithoutMmu(destination));
            Assert.Equal(0xABCDEF01u, memory.Read32WithoutMmu(destination + 4));
            Assert.Equal(0x11223344u, memory.Read32WithoutMmu(destination - 4));
            Assert.Equal(0x55667788u, memory.Read32WithoutMmu(destination + 8));
        }
        finally
        {
            try
            {
                memory.TerminateAddressMap();
            }
            finally
            {
                memory.ReleaseAddressSpace();
                (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                    platform.AramSize, platform.AramMask) = previous;
            }
        }
    }

    [Fact]
    public unsafe void NativeStoreQueueWritesTheLastRamBurstThroughAMirror()
    {
        if (!OperatingSystem.IsWindows() ||
            System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture !=
            System.Runtime.InteropServices.Architecture.X64)
            return;

        const uint ramSize = 16 * 1024 * 1024;
        const uint vramSize = 8 * 1024 * 1024;
        const uint aramSize = 2 * 1024 * 1024;
        const uint burst = 32;
        var platform = Sh4DreamcastRuntime.Platform;
        var previous = (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
            platform.AramSize, platform.AramMask);
        var memory = Sh4DreamcastRuntime.AddressSpace;
        try
        {
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) =
                (ramSize, ramSize - 1, vramSize, vramSize - 1, aramSize, aramSize - 1);
            memory.ReserveAddressSpace();
            Assert.True(memory.VirtualMemoryEnabled);
            memory.InitializeMappings();
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress0, 3u << 2);

            var context = memory.RecompilerContext;
            context.StoreQueues[..(int)burst].Fill(0x55);
            context.StoreQueues[(int)burst..].Fill(0xA6);
            var write = (delegate* unmanaged<uint, nint, void>)context.StoreQueueWriter;
            write(0xE1FFFFE0, (nint)context.NativeAddress);

            var lastBurst = new ReadOnlySpan<byte>((void*)(memory.RamBuffer + ramSize - burst), (int)burst);
            Assert.True(lastBurst.SequenceEqual(context.StoreQueues[(int)burst..]));
            Assert.Equal(0, *(byte*)memory.RamBuffer);
            Assert.Equal(0, *(byte*)(memory.RamBuffer + ramSize - burst - 1));
        }
        finally
        {
            memory.ReleaseAddressSpace();
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) = previous;
        }
    }

    [Fact]
    public unsafe void RenderToTextureUsesClippedSourceRowsAndWrapsAtEndOfVram()
    {
        const uint vramSize = 4096;
        var platform = Sh4DreamcastRuntime.Platform;
        uint previousSize = platform.VramSize;
        uint previousMask = platform.VramMask;
        PvrMemory.Vram.Allocate(vramSize);
        try
        {
            platform.VramSize = vramSize;
            platform.VramMask = vramSize - 1;
            PvrMemory.Vram.Zero();

            var source = new byte[4 * 3 * 4];
            source[(4 + 1) * 4] = 255;
            source[(4 + 2) * 4 + 1] = 255;
            source[(8 + 1) * 4 + 2] = 255;
            var clip = new PvrRect(new PvrInt2(1, 1), new PvrInt2(2, 2));
            var control = new PvrRegisters.FB_W_CTRL_type { fb_packmode = 1 };
            byte* vram = PvrMemory.VramPointer;
            fixed (byte* pixels = source)
                PvrTextureCache.WriteTextureToVram(4, 3, pixels, (ushort*)(vram + vramSize - 12),
                    control, 8, clip);

            Assert.Equal(0xF800, *(ushort*)(vram + vramSize - 2));
            Assert.Equal(0x07E0, *(ushort*)vram);
            Assert.Equal(0x001F, *(ushort*)(vram + 6));
            Assert.Equal(0, *(ushort*)(vram + vramSize - 4));
            Assert.Equal(0, *(ushort*)(vram + 2));
        }
        finally
        {
            PvrMemory.Vram.Free();
            platform.VramSize = previousSize;
            platform.VramMask = previousMask;
        }
    }
}
