using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class DreamcastMemoryTests
{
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
