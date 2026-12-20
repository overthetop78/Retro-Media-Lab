using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
using System.Reflection;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Compilation;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi;

public sealed class Sh2NativeCachedReadTests
{
    private static readonly Action<Sh2<Sh7095.CpuBus>, ushort> Interpret = typeof(Sh2<Sh7095.CpuBus>)
        .GetMethod("ExecuteOpcode", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<Sh2<Sh7095.CpuBus>, ushort>>();

    [Fact]
    public void CacheReadsMatchSizesWaysModesAlignmentAndRequiredCallbacks()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        Sh7095? a = null, b = null; var busA = new Bus(); var busB = new Bus();
        try
        {
            a = new(busA); b = new(busB); b.Cpu.UseNativeCachedReads = true;
            foreach (int size in new[] { 1, 2, 4 })
            {
                Sh2X64Block? block = null;
                try
                {
                    ushort opcode = (ushort)(0x6100 + (size == 1 ? 0 : size == 2 ? 1 : 2));
                    block = Sh2X64Block.TryCompile([opcode], true, true)!;
                    foreach (uint start in new uint[] { 0x1000, 0x02001000, 0x06001000, 0x4000, 0xc0000200 })
                    foreach (int way in new[] { 0, 1, 2, 3 })
                    foreach (byte control in new byte[] { 0, 1, 3, 5, 9 })
                    foreach (bool direct in new[] { false, true })
                    for (int offset = 0; offset < 16; offset++)
                    {
                        Configure(a, start, way, control, direct); Configure(b, start, way, control, direct);
                        uint address = start + (uint)offset;
                        Prepare(a, address, false); Prepare(b, address, false); b.Cpu.ResetNativeTimingProfile();
                        busA.Reads.Clear(); busB.Reads.Clear();
                        Interpret(a.Cpu, opcode); b.Cpu.ExecuteX64Payload(block);
                        bool ram = start >> 29 == 6;
                        bool pure = start < 0x4000 || start is >= 0x02000000 and < 0x06040000;
                        bool hit = !direct && (ram || pure && (control & 5) == 1 && ((control & 8) == 0 || way >= 2) && offset <= 16 - size);
                        Assert.Equal(hit ? 1UL : 0UL, b.Cpu.GetNativeTimingProfile().CachedReadHits);
                        Assert.Equal(hit ? 0UL : 1UL, b.Cpu.GetNativeTimingProfile().CallbackCalls);
                        Assert.Equal(busA.Reads, busB.Reads);
                        Equal(a, b);
                    }
                }
                finally { block?.Dispose(); }
            }
        }
        finally { try { b?.Cpu.ClearCodeCache(); } finally { a?.Cpu.ClearCodeCache(); } }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DueEventsAndPolicyChangesKeepTheBusPath(bool switchMode)
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        Sh7095? a = null, b = null; Sh2X64Block? block = null; var busA = new Bus(); var busB = new Bus();
        try
        {
            a = new(busA); b = new(busB); b.Cpu.UseNativeCachedReads = true;
            Configure(a, 0x06001000, 3, 1, false); Configure(b, 0x06001000, 3, 1, false);
            if (!switchMode)
            {
                Prepare(a, 0x06001000, true); Prepare(b, 0x06001000, true);
                block = Sh2X64Block.TryCompile([0x6102], true, true)!;
                Interpret(a.Cpu, 0x6102); b.Cpu.ExecuteX64Payload(block);
                Assert.Equal(0UL, b.Cpu.GetNativeTimingProfile().CachedReadHits);
            }
            else
            {
                Prepare(a, 0x10000000, false); Prepare(b, 0x10000000, false);
                a.Cpu.R[2] = b.Cpu.R[2] = 0x06001000;
                busA.OnRead = () => { a.MemoryMode = Sh7095MemoryMode.DirectMapped; busA.OnRead = null; GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true); };
                busB.OnRead = () => { b.MemoryMode = Sh7095MemoryMode.DirectMapped; busB.OnRead = null; GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true); };
                block = Sh2X64Block.TryCompile([0x6102, 0x6322], true, true)!;
                Interpret(a.Cpu, 0x6102); Interpret(a.Cpu, 0x6322); b.Cpu.ExecuteX64Payload(block);
                Assert.Equal(0UL, b.Cpu.GetNativeTimingProfile().CachedReadHits);
            }
            Equal(a, b);
        }
        finally
        {
            busA.OnRead = busB.OnRead = null;
            try { block?.Dispose(); } finally { try { b?.Cpu.ClearCodeCache(); } finally { a?.Cpu.ClearCodeCache(); } }
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void FullExecutionKeepsPinsMacModeChangesAndFaultRecovery(bool fault, bool live)
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        Sh7095? a = null, b = null; var busA = new Bus(); var busB = new Bus();
        try
        {
            a = new(busA); b = new(busB);
            Configure(a, 0x06001000, 3, 1, false); Configure(b, 0x06001000, 3, 1, false);
            ushort[] words = [0x6102, 0x6321, 0x402f, 0x2011, 0xaffa, 0x0009];
            foreach (var soc in new[] { a, b })
            {
                for (int i = 0; i < words.Length; i++) soc.Write16((uint)(0xc0000800 + i * 2), words[i]);
                soc.Cpu.ProgramCounter = 0xc0000800; soc.Cpu.R[0] = 0xc0000200; soc.Cpu.R[2] = 0x06001000;
                soc.Cpu.AccelerateIdleLoops = false;
            }
            b.Cpu.UseCompiledBlocks = b.Cpu.UseFullX64Blocks = b.Cpu.UseMultiInstructionX64Blocks = true;
            b.Cpu.UseNativeCachedReads = b.Cpu.UseNativeTimingProfile = true;
            b.Cpu.UseLiveX64Context = live;
            for (int pass = 0; pass < 3; pass++)
            {
                if (pass == 1)
                {
                    a.MemoryMode = b.MemoryMode = Sh7095MemoryMode.DirectMapped;
                    if (fault)
                    {
                        busA.OnRead = () => { a.Cpu.ClearCodeCache(); throw new InvalidOperationException("fault"); };
                        busB.OnRead = () => { b.Cpu.ClearCodeCache(); throw new InvalidOperationException("fault"); };
                        Assert.Throws<InvalidOperationException>(() => a.Cpu.Execute(128));
                        Assert.Throws<InvalidOperationException>(() => b.Cpu.Execute(128));
                        busA.OnRead = busB.OnRead = null;
                        Equal(a, b); GC.Collect(); GC.WaitForPendingFinalizers();
                    }
                }
                if (pass == 2) a.MemoryMode = b.MemoryMode = Sh7095MemoryMode.Cached;
                foreach (int budget in new[] { 1, 2, 3, 17, 64, 127, 511 })
                {
                    Assert.Equal(a.Cpu.Execute(budget), b.Cpu.Execute(budget)); Equal(a, b);
                }
            }
            Assert.True(b.Cpu.GetNativeTimingProfile().CachedReadHits > 0);
            Assert.Equal(0, b.Cpu.CompiledBodyBuildCount);
        }
        finally
        {
            busA.OnRead = busB.OnRead = null;
            try { b?.Cpu.ClearCodeCache(); } finally { a?.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void EveryLruStateMatchesNativeReadMasksAndAddressArray()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        var a = new Sh7095(new Bus()); var b = new Sh7095(new Bus());
        Sh2X64Block? block = null;
        try
        {
            b.Cpu.UseNativeCachedReads = true;
            block = Sh2X64Block.TryCompile([0x6102], true, true)!;
            for (int way = 0; way < 4; way++)
            for (uint lru = 0; lru < 64; lru++)
            {
                Configure(a, 0x1000, way, 1, false); Configure(b, 0x1000, way, 1, false);
                foreach (var soc in new[] { a, b })
                {
                    soc.Write8(0xfffffe92, (byte)(1 | way << 6));
                    soc.Write32(0x60001004, lru << 4);
                    Prepare(soc, 0x1000, false);
                }
                uint expected = way switch { 0 => lru & 7, 1 => (lru & 0x39) | 0x20, 2 => (lru & 0x3e) | 0x14, _ => lru | 0x0b };
                Interpret(a.Cpu, 0x6102); b.Cpu.ExecuteX64Payload(block);
                Assert.Equal(expected, (a.Read32(0x60000000) >> 4) & 63);
                Assert.Equal(expected, (b.Read32(0x60000000) >> 4) & 63);
                Equal(a, b);
            }
        }
        finally { try { block?.Dispose(); } finally { try { b.Cpu.ClearCodeCache(); } finally { a.Cpu.ClearCodeCache(); } } }
    }

    [Fact]
    public void ReplacementUsesHardwareOrderAndCompilerLookupsLeaveLruUntouched()
    {
        var soc = new Sh7095(new Bus());
        try
        {
            soc.Write8(0xfffffe92, 1);
            foreach (int way in new[] { 3, 2, 1, 0 })
            {
                uint address = (uint)((3 - way) * 1024);
                soc.Read32(address);
                soc.Write8(0xfffffe92, (byte)(1 | way << 6));
                Assert.Equal(address | 4u, soc.Read32(0x60000000) & ~0x3f0u);
            }
            uint before = soc.Read32(0x60000000);
            var bus = new Sh7095.CpuBus(soc);
            Assert.True(bus.TryMapFetch(0, out _, out _, out _));
            bus.CodeVersion(0);
            Assert.Equal(before, soc.Read32(0x60000000));
        }
        finally { soc.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void CcrIdenticalWritesKeepMappingAndExplicitPurgeClearsLruAndValidity()
    {
        var soc = new Sh7095(new Bus());
        try
        {
            soc.Write8(0xfffffe92, 1); soc.Read32(0);
            var bus = new Sh7095.CpuBus(soc);
            uint version = bus.FetchMapVersion;
            soc.Write8(0xfffffe92, 1);
            Assert.Equal(version, bus.FetchMapVersion);
            Assert.NotEqual(0u, soc.Read32(0x60000000) & 0x3f0u);
            soc.Write8(0xfffffe92, 0x11);
            Assert.NotEqual(version, bus.FetchMapVersion);
            Assert.Equal(0u, soc.Read32(0x60000000) & 0x3f4u);
            version = bus.FetchMapVersion;
            soc.Write8(0xfffffe92, 0x11);
            Assert.NotEqual(version, bus.FetchMapVersion);
            soc.Write8(0xfffffe92, 9);
            Assert.Equal(9, soc.Read8(0xfffffe92));
        }
        finally { soc.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void TimedAccessDelegatesOnlyPhysicalExternalAddresses()
    {
        var external = new Bus(); var soc = new Sh7095(external);
        try
        {
            var bus = new Sh7095.CpuBus(soc);
            Assert.False(bus.IsTimedAccess(0xc0000300));
            Assert.Null(external.LastTimedAddress);
            Assert.True(bus.IsTimedAccess(0xfffffe92));
            Assert.Null(external.LastTimedAddress);
            external.TimedResult = false;
            Assert.False(bus.IsTimedAccess(0x26001234));
            Assert.Equal(0x06001234u, external.LastTimedAddress);
            external.TimedResult = true;
            Assert.True(bus.IsTimedAccess(0x00001000));
            Assert.Equal(0x1000u, external.LastTimedAddress);
        }
        finally { soc.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void CachedInstructionFetchesAndDataHitsKeepNativeLruIdentical()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        var a = new Sh7095(new Sh2Tests.MemoryBus()); var b = new Sh7095(new Sh2Tests.MemoryBus());
        try
        {
            foreach (var soc in new[] { a, b })
            {
                soc.Write16(0x100, 0x6102); soc.Write16(0x102, 0xaffd); soc.Write16(0x104, 0x0009);
                soc.Write32(0x500, 0x12345678);
                soc.Write8(0xfffffe92, 1);
                soc.Read32(0x100); soc.Read32(0x500);
                soc.Cpu.ProgramCounter = 0x100; soc.Cpu.R[0] = 0x500;
                soc.Cpu.AccelerateIdleLoops = false;
            }
            b.Cpu.UseCompiledBlocks = b.Cpu.UseFullX64Blocks = b.Cpu.UseMultiInstructionX64Blocks = true;
            b.Cpu.UseNativeCachedReads = true;
            foreach (int budget in new[] { 1, 2, 3, 17, 64, 127 })
            {
                Assert.Equal(a.Cpu.Execute(budget), b.Cpu.Execute(budget));
                Equal(a, b);
            }
            Assert.True(b.Cpu.FullNativeInstructions > 0);
        }
        finally { try { b.Cpu.ClearCodeCache(); } finally { a.Cpu.ClearCodeCache(); } }
    }

    private static void Configure(Sh7095 soc, uint start, int way, byte control, bool direct)
    {
        soc.Reset(); soc.MemoryMode = Sh7095MemoryMode.Cached;
        soc.Write8(0xfffffe92, (byte)(1 | way << 6));
        soc.Write8(0x60000000 | (start & 0x1ffffff0) | 4, 0);
        int line = way * 64 + (int)(start >> 4 & 63);
        uint cache = start >> 29 == 6 ? start & 4095 : (uint)(line * 16);
        for (int i = 0; i < 16; i++) soc.Write8(0xc0000000 + cache + (uint)i, (byte)(0x80 + i * 7));
        soc.Write8(0xfffffe92, control);
        if (direct) soc.MemoryMode = Sh7095MemoryMode.DirectMapped;
    }
    private static void Prepare(Sh7095 soc, uint address, bool due)
    {
        uint[] state = new uint[Sh2X64Context.Words]; soc.Cpu.CaptureX64State(state);
        state[Sh2X64Context.BusDeadlineLow] = state[Sh2X64Context.BusDeadlineHigh] = due ? 0 : uint.MaxValue;
        soc.Cpu.RestoreX64State(state); soc.Cpu.R[0] = address;
    }
    private static void Equal(Sh7095 a, Sh7095 b)
    {
        uint[] expected = new uint[Sh2X64Context.Words], actual = new uint[expected.Length];
        a.Cpu.CaptureX64State(expected); b.Cpu.CaptureX64State(actual);
        Assert.Equal(a.Cpu.R, b.Cpu.R); Assert.Equal(expected, actual);
        byte[] stateA = new byte[Sh7095.ContextSize], stateB = new byte[stateA.Length];
        a.Cpu.SynchronizeBusClock(); b.Cpu.SynchronizeBusClock(); a.SaveContext(stateA); b.SaveContext(stateB);
        Assert.Equal(stateA, stateB);
    }
    private sealed class Bus : ISh2Bus
    {
        internal readonly List<(uint Address, int Size)> Reads = [];
        internal Action? OnRead;
        internal uint? LastTimedAddress;
        internal bool? TimedResult;
        public bool IsTimedAccess(uint address) { LastTimedAddress = address; return TimedResult ?? !(address < 0x4000 || address is >= 0x02000000 and < 0x06040000); }
        private static byte Value(uint a) => (byte)(a * 13 + (a >> 10) + 3);
        public byte Read8(uint address) { Reads.Add((address, 1)); OnRead?.Invoke(); return Value(address); }
        public ushort Read16(uint address) { Reads.Add((address, 2)); OnRead?.Invoke(); return (ushort)(Value(address) << 8 | Value(address + 1)); }
        public uint Read32(uint address) { Reads.Add((address, 4)); OnRead?.Invoke(); return (uint)(Value(address) << 24 | Value(address + 1) << 16 | Value(address + 2) << 8 | Value(address + 3)); }
        public void Write8(uint address, byte value) { } public void Write16(uint address, ushort value) { } public void Write32(uint address, uint value) { }
        public int WaitStates(uint address, bool write) => 2;
    }
}
