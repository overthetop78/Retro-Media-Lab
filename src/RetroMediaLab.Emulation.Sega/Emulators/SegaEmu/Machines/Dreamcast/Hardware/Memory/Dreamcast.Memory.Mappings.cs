using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private const uint Megabyte = 1024 * 1024;
    private const uint MaximumVramSize = 16 * Megabyte;
    private const uint MaximumAramSize = 8 * Megabyte;
    private const uint RamStartOffset = 0;

    public bool ReserveAddressSpace()
    {
        if (Sh4Machine.NativeMemoryBase != 0)
            return true;

        Sh4Machine.ReserveHostAddressSpace(Sh4Machine.MaximumRamSize + MaximumVramSize + MaximumAramSize + 32 * Megabyte);
        return true;
    }

    private static void TerminateMappings()
    {
        if (Sh4Machine.NativeMemoryBase == 0)
        {
            FreePages(Sh4Machine.NativeControlBlock);
            Sh4Machine.NativeControlBlock = 0;
            Sh4Machine.MainRamRegion.Free();
            PvrMemory.Vram.Free();
            AicaInterface.RamRegion.Free();
            FreePages((nuint)PvrMemory.ElanRam);
            PvrMemory.ElanRam = null;
            Sh4Machine.ClearMemoryMappings();
            Sh4Machine.BindProtectedMemory(default);
        }
    }

    public void InitializeMappings()
    {
        TerminateMappings();

        Sh4MachinePlatform platform = Sh4Machine.Platform;
        uint ramSize = platform.RamSize;
        uint vramSize = platform.VramSize;
        uint aramSize = platform.AramSize;
        uint eramSize = PvrMemory.ElanRamSize;
        if (Sh4Machine.NativeMemoryBase == 0)
        {
            Trace.TraceWarning("Warning! nvmem is DISABLED (due to failure or not being built-in)");
            Sh4Machine.AllocateNativeControlBlock();

            Sh4Machine.MainRamRegion.Allocate(ramSize);
            PvrMemory.Vram.Allocate(vramSize);
            AicaInterface.RamRegion.Allocate(aramSize);
            PvrMemory.ElanRam = eramSize == 0 ? null : (byte*)AllocatePages(eramSize);
        }
        else
        {
            Trace.TraceInformation("Info: nvmem is enabled");
            Trace.TraceInformation($"Info: p_sh4rcb: 0x{Sh4Machine.NativeControlBlock:x} ram_base: 0x{Sh4Machine.NativeMemoryBase:x}");
            uint vramStartOffset = RamStartOffset + ramSize;
            uint aramStartOffset = vramStartOffset + vramSize;
            uint eramStartOffset = aramStartOffset + aramSize;
            var mappings = new Sh4VirtualMemory.Mapping[]
            {
                new() { StartAddress = 0x00000000, EndAddress = 0x00800000 },
                new() { StartAddress = 0x00800000, EndAddress = 0x01000000, MemoryOffset = aramStartOffset, MemorySize = aramSize },
                new() { StartAddress = 0x01000000, EndAddress = 0x04000000 },
                new() { StartAddress = 0x04000000, EndAddress = 0x05000000, MemoryOffset = vramStartOffset, MemorySize = vramSize, AllowWrites = true },
                new() { StartAddress = 0x05000000, EndAddress = 0x06000000 },
                new() { StartAddress = 0x06000000, EndAddress = 0x07000000, MemoryOffset = vramStartOffset, MemorySize = vramSize, AllowWrites = true },
                new() { StartAddress = 0x07000000, EndAddress = 0x08000000 },
                new() { StartAddress = 0x08000000, EndAddress = 0x0A000000 },
                new() { StartAddress = 0x0A000000, EndAddress = 0x0C000000, MemoryOffset = eramStartOffset, MemorySize = eramSize, AllowWrites = true },
                new() { StartAddress = 0x0C000000, EndAddress = 0x10000000, MemoryOffset = RamStartOffset, MemorySize = ramSize, AllowWrites = true },
                new() { StartAddress = 0x10000000, EndAddress = 0x20000000 },
                new() { StartAddress = 0x20000000, EndAddress = 0x20800000, MemoryOffset = aramStartOffset, MemorySize = aramSize, AllowWrites = true }
            };
            Sh4VirtualMemory.CreateMappings(mappings);
            AicaInterface.RamRegion.SetRegion((byte*)(Sh4Machine.NativeMemoryBase + 0x20000000), aramSize);
            PvrMemory.Vram.SetRegion((byte*)(Sh4Machine.NativeMemoryBase + 0x04000000), vramSize);
            Sh4Machine.MainRamRegion.SetRegion((byte*)(Sh4Machine.NativeMemoryBase + 0x0C000000), ramSize);
            PvrMemory.ElanRam = eramSize == 0 ? null : (byte*)(Sh4Machine.NativeMemoryBase + 0x0A000000);
        }

        Sh4Machine.BindProtectedMemory(new Sh4MemoryWriteRegion(
            (nuint)PvrMemory.VramPointer, PvrMemory.VramSize, PvrMemory.VramMask,
            0x20000000, 4, PvrMemory.ManagedWriteLock,
            PvrMemory.PrepareManagedWrite, PvrMemory.PrepareManagedWriteLocked));
        PvrMemory.BindHostMemory(ProtectVram, UnprotectVram, Sh4Machine.GetProtectedMemoryOffset);
        Sh4Machine.BindNativeContext();
        AicaInterface.RamRegion.Zero();
        PvrMemory.Vram.Zero();
        Sh4Machine.MainRamRegion.Zero();
        Trace.TraceInformation(
            $"BASE 0x{Sh4Machine.NativeMemoryBase:x} RAM({ramSize / Megabyte} MB) 0x{(nuint)Unsafe.AsPointer(ref Sh4Machine.MainRamRegion[0]):x} "
            + $"VRAM64({vramSize / Megabyte} MB) 0x{(nuint)PvrMemory.VramPointer:x} "
            + $"ARAM({aramSize / Megabyte} MB) 0x{(nuint)Unsafe.AsPointer(ref AicaInterface.RamRegion[0]):x}");
    }

    public void ReleaseAddressSpace()
    {
        try
        {
            Sh4Machine.UnbindNativeContext();
            if (Sh4Machine.NativeMemoryBase != 0)
            {
                try
                {
                    Sh4VirtualMemory.Destroy();
                }
                finally
                {
                    Sh4Machine.NativeMemoryBase = 0;
                    Sh4Machine.NativeControlBlock = 0;
                    Sh4Machine.MainRamRegion.Free();
                    PvrMemory.Vram.Free();
                    AicaInterface.RamRegion.Free();
                    PvrMemory.ElanRam = null;
                    Sh4Machine.ClearMemoryMappings();
                    Sh4Machine.BindProtectedMemory(default);
                }
            }
            else
            {
                UnprotectVram(0, PvrMemory.VramSize);
                TerminateMappings();
            }
        }
        finally
        {
            PvrMemory.UnbindHostMemory();
        }
    }

    private static nuint AllocatePages(nuint size) =>
        (nuint)NativeMemory.AlignedAlloc(size, (nuint)Environment.SystemPageSize);

    private static void FreePages(nuint pointer) => NativeMemory.AlignedFree((void*)pointer);

}
