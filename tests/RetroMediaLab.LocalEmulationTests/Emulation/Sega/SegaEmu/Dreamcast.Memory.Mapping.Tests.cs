using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

[Collection("Dreamcast boot")]
public sealed class DreamcastMemoryMappingTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public unsafe void DmaContinuesThroughRamMirrorAtEitherEndOfTheCopy(bool mirroredSource)
    {
        const uint ramSize = 16 * 1024 * 1024;
        const uint vramSize = 8 * 1024 * 1024;
        const uint aramSize = 2 * 1024 * 1024;
        const uint mirror = 0x0CFFFFFC;
        const uint contiguous = 0x0C001000;
        var platform = DreamcastBoard.Instance.Sh4.Runtime.Platform;
        var previous = (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
            platform.AramSize, platform.AramMask);
        var memory = DreamcastBoard.Instance.Sh4.Runtime.AddressSpace;
        using var mapping = new MappingScope();
        var map = mapping.Map;
        try
        {
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) =
                (ramSize, ramSize - 1, vramSize, vramSize - 1, aramSize, aramSize - 1);
            map.ReserveAddressSpace();
            map.InitializeMappings();
            memory.InitializeAddressMap();
            memory.MapBlockMirror(memory.RamBuffer, 0x0C, 0x0F, ramSize);
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var readWindowsCe = typeof(Sh4Mmu).GetMethod("ReadWindowsCeRam32", flags)!
                .CreateDelegate<Func<uint, uint>>(memory.RecompilerContext.Mmu);
            memory.Write8WithoutMmu(0x0CFFFFFF, 0x12);
            memory.Write8WithoutMmu(0x0C000000, 0x34);
            memory.Write8WithoutMmu(0x0C000001, 0x56);
            memory.Write8WithoutMmu(0x0C000002, 0x78);
            Assert.Equal(0x78563412u, readWindowsCe(0x0CFFFFFF));
            memory.Write32WithoutMmu(0x0c001010, 0x0badf00d);
            memory.Write8WithoutMmu(0x0c001014, 0xaa);
            Assert.Equal(0x0badf00du, readWindowsCe(0x0c001010));
            Assert.Equal(0xaa0badf0u, readWindowsCe(0x0c001011));
            for (int i = 0; i < 8; i++)
                memory.Write8WithoutMmu(0x0cfffffcu + (uint)i, (byte)(0x11 * (i + 1)));
            Assert.Equal(0x44332211u, readWindowsCe(0x0cfffffc));
            Assert.Equal(0x55443322u, readWindowsCe(0x0cfffffd));
            Assert.Equal(0x66554433u, readWindowsCe(0x0cfffffe));
            Assert.Equal(0x77665544u, readWindowsCe(0x0cffffff));
            Assert.Equal(0x5544, memory.Read16(0x0cffffff));
            Assert.Equal(0x66554433u, memory.Read<uint>(0x0cfffffe));
            Assert.Equal(0x8877665544332211ul, memory.Read<ulong>(0x0cfffffc));
            memory.Write(0x0cffffff, (ushort)0xa1b2);
            Assert.Equal(0xb2, memory.Read8(0x0cffffff));
            Assert.Equal(0xa1, memory.Read8(0x0d000000));
            memory.Write(0x0cfffffe, 0x10203040u);
            Assert.Equal(0x10203040u, memory.Read32(0x0cfffffe));
            memory.Write(0x0cfffffc, 0x0123456789abcdeful);
            Assert.Equal(0x0123456789abcdeful, memory.Read64(0x0cfffffc));
            Assert.Equal(0x01234567u, memory.Read32(0x0d000000));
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

            // Different source/destination boundaries must not extend either direct view.
            memory.MapBlock(memory.RamBuffer + 0x200000, 0x30, 0x30, 0xFFFF);
            for (uint i = 0; i < 12; i++)
                memory.Write8WithoutMmu(0x0CFFFFFA + i, (byte)(0x40 + i));
            memory.Write8WithoutMmu(0x3000FFFB, 0xA5);
            memory.Write8WithoutMmu(0x30010008, 0x5A);
            memory.CopyBlockWithoutMmu(0x3000FFFC, 0x0CFFFFFA, 12);
            for (uint i = 0; i < 12; i++)
                Assert.Equal((byte)(0x40 + i), memory.Read8WithoutMmu(0x3000FFFC + i));
            Assert.Equal(0xA5, memory.Read8WithoutMmu(0x3000FFFB));
            Assert.Equal(0x5A, memory.Read8WithoutMmu(0x30010008));
            Assert.True(memory.GetMemoryPointer(0x0CFFFFFF, 1) != null);
            Assert.True(memory.GetWritableMemoryPointer(0x0CFFFFFF, 2) == null);
            Assert.True(memory.GetMemoryPointer(0x0C000001, uint.MaxValue) == null);
            Assert.True(memory.GetMemoryPointer(0x20000000, 4) == null);
            memory.WriteBlockWithoutMmu(0x20000000, null, 0);

            var reads = new List<(int Width, uint Address)>();
            var writes = new List<(int Width, uint Address, uint Value)>();
            int handler = memory.RegisterHandler(
                address => { reads.Add((1, address)); return 0x80; },
                address => { reads.Add((2, address)); return 0x8001; },
                address => { reads.Add((4, address)); return 0xDEADBEEF; },
                (address, value) => writes.Add((1, address, value)),
                (address, value) => writes.Add((2, address, value)),
                (address, value) => writes.Add((4, address, value)));
            memory.MapHandler(handler, 0x20, 0x20);
            Assert.Equal((sbyte)-128, memory.Read<sbyte>(0x20000000));
            Assert.Equal((short)-32767, memory.Read<short>(0x20000000));
            Assert.Equal(0x8001, memory.Read16(0x20000000));
            Assert.Equal(0xDEADBEEFDEADBEEFul, memory.Read64(0x20000000));
            Assert.Equal(new[] { (1, 0x20000000u), (2, 0x20000000u), (2, 0x20000000u),
                (4, 0x20000000u), (4, 0x20000004u) }, reads);
            memory.Write8(0x20000000, 0x12);
            memory.Write16(0x20000000, 0x3456);
            memory.Write32(0x20000000, 0x789ABCDE);
            memory.Write64(0x20000000, 0x0123456789ABCDEF);
            Assert.Equal(new[] { (1, 0x20000000u, 0x12u), (2, 0x20000000u, 0x3456u),
                (4, 0x20000000u, 0x789ABCDEu), (4, 0x20000000u, 0x89ABCDEFu),
                (4, 0x20000004u, 0x01234567u) }, writes);
            memory.MapBlock(memory.RamBuffer, 0x1F, 0x1F, ramSize - 1);
            memory.Write32(0x1FFFFFFC, 0x11223344);
            reads.Clear();
            Assert.Equal(0xDEADBEEF11223344ul, memory.Read64(0x1FFFFFFC));
            Assert.Equal(new[] { (4, 0x20000000u) }, reads);
            writes.Clear();
            memory.Write64(0x1FFFFFFC, 0x55667788AABBCCDD);
            Assert.Equal(0xAABBCCDDu, memory.Read32(0x1FFFFFFC));
            Assert.Equal(new[] { (4, 0x20000000u, 0x55667788u) }, writes);

            reads.Clear();
            writes.Clear();
            memory.CopyBlockWithoutMmu(0x20000000, 0x20000000, 0);
            Assert.Empty(reads);
            Assert.Empty(writes);
            memory.CopyBlockWithoutMmu(0x0C002000, 0x20000000, 7);
            Assert.Equal(new[] { (4, 0x20000000u), (2, 0x20000004u), (1, 0x20000006u) }, reads);
            Assert.Equal(0xDEADBEEFu, memory.Read32WithoutMmu(0x0C002000));
            Assert.Equal(0x8001, memory.Read16(0x0C002004));
            Assert.Equal(0x80, memory.Read8WithoutMmu(0x0C002006));
            for (uint i = 0; i < 11; i++)
                memory.Write8WithoutMmu(0x0C003000 + i, (byte)(i + 1));
            writes.Clear();
            memory.CopyBlockWithoutMmu(0x1FFFFFFC, 0x0C003000, 11);
            Assert.Equal(0x04030201u, memory.Read32WithoutMmu(0x1FFFFFFC));
            Assert.Equal(new[] { (4, 0x20000000u, 0x08070605u),
                (2, 0x20000004u, 0x0A09u), (1, 0x20000006u, 0x0Bu) }, writes);
        }
        finally
        {
            try
            {
                memory.TerminateAddressMap();
            }
            finally
            {
                map.ReleaseAddressSpace();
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
        var platform = DreamcastBoard.Instance.Sh4.Runtime.Platform;
        var previous = (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
            platform.AramSize, platform.AramMask);
        var memory = DreamcastBoard.Instance.Sh4.Runtime.AddressSpace;
        using var mapping = new MappingScope();
        var map = mapping.Map;
        try
        {
            (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                platform.AramSize, platform.AramMask) =
                (ramSize, ramSize - 1, vramSize, vramSize - 1, aramSize, aramSize - 1);
            map.ReserveAddressSpace();
            Assert.True(memory.VirtualMemoryEnabled);
            map.InitializeMappings();
            memory.InitializeAddressMap();
            memory.MapBlockMirror(memory.RamBuffer, 0x0C, 0x0F, ramSize);
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress0, 3u << 2);
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress1, 3u << 2);

            var context = memory.RecompilerContext;
            context.StoreQueues[..(int)burst].Fill(0x55);
            context.StoreQueues[(int)burst..].Fill(0xA6);
            var write = (delegate* unmanaged<uint, nint, void>)context.StoreQueueWriter;
            write(0xE1FFFFE0, (nint)context.NativeAddress);

            var lastBurst = new ReadOnlySpan<byte>((void*)(memory.RamBuffer + ramSize - burst), (int)burst);
            Assert.True(lastBurst.SequenceEqual(context.StoreQueues[(int)burst..]));
            Assert.Equal(0, *(byte*)memory.RamBuffer);
            Assert.Equal(0, *(byte*)(memory.RamBuffer + ramSize - burst - 1));

            var writes = new List<(uint Address, uint Value)>();
            int handler = memory.RegisterHandler(_ => 0, _ => 0, _ => 0,
                (_, _) => { }, (_, _) => { }, (address, value) => writes.Add((address, value)));
            memory.MapHandler(handler, 0x14, 0x14);
            memory.CacheRegisters.WriteQueueAddress(Sh4MemoryMappedRegisters.QueueAddress1, 5u << 2);
            write = (delegate* unmanaged<uint, nint, void>)context.StoreQueueWriter;
            write(0xE0000020, (nint)context.NativeAddress);
            Assert.Equal(8, writes.Count);
            for (uint word = 0; word < 8; word++)
                Assert.Equal((0x14000020 + word * 4, 0xA6A6A6A6u), writes[(int)word]);
            write(0xE0000100, (nint)context.NativeAddress);
            Assert.Equal(0x55555555u, memory.Read32WithoutMmu(0x0C000100));
            Assert.Equal(8, writes.Count);
        }
        finally
        {
            try
            {
                memory.TerminateAddressMap();
            }
            finally
            {
                map.ReleaseAddressSpace();
                (platform.RamSize, platform.RamMask, platform.VramSize, platform.VramMask,
                    platform.AramSize, platform.AramMask) = previous;
            }
        }
    }

    private sealed class MappingScope : IDisposable
    {
        private readonly ISh4MemoryMap _previous = DreamcastBoard.Instance.Sh4.Runtime.AddressSpace.ExternalMemoryMap;
        private readonly HollyChip _holly;
        internal DreamcastMemoryMap Map { get; } = new(DreamcastBoard.Instance.Sh4, DreamcastBoard.Instance.AicaChip,
            DreamcastBoard.Instance.NvMemory, DreamcastBoard.Instance.Network, DreamcastBoard.Instance.Options,
            DreamcastBoard.Instance.SynchronizeAudio);
        internal MappingScope()
        {
            _holly = new(new DreamcastHollyHost(DreamcastBoard.Instance.Sh4, DreamcastBoard.Instance.AicaChip, () => { }), new DreamcastHollyGpu(), MapleMachine.Bus);
            bool connected = false;
            try
            {
                Map.BindHolly(_holly);
                DreamcastBoard.Instance.Sh4.BindMemoryMap(Map);
                connected = true;
            }
            finally { if (!connected) _holly.Dispose(); }
        }
        public void Dispose()
        {
            try { _holly.Dispose(); }
            finally { DreamcastBoard.Instance.Sh4.Runtime.AddressSpace.ExternalMemoryMap = _previous; }
        }
    }
}
