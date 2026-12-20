using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private const uint Megabyte = 1024 * 1024;
    private const uint MaximumVramSize = 16 * Megabyte;
    private const uint MaximumAramSize = 8 * Megabyte;
    private const uint RamStartOffset = 0;

    public bool ReserveAddressSpace()
    {
        if (_sh4.NativeMemoryBase != 0)
            return true;

        _sh4.ReserveHostAddressSpace(_sh4.MaximumRamSize + MaximumVramSize + MaximumAramSize + 32 * Megabyte);
        return true;
    }

    private void TerminateMappings()
    {
        if (_sh4.NativeMemoryBase == 0)
        {
            FreePages(_sh4.NativeControlBlock);
            _sh4.NativeControlBlock = 0;
            _sh4.MainRamRegion.Free();
            _holly.VideoRam.Free();
            _aica.RamRegion.Free();
            FreePages((nuint)_holly.GraphicsElanRam);
            _holly.GraphicsElanRam = null;
            _sh4.ClearMemoryMappings();
            _sh4.BindProtectedMemory(default);
        }
    }

    public void InitializeMappings()
    {
        TerminateMappings();

        Sh4MachinePlatform platform = _sh4.Platform;
        uint ramSize = platform.RamSize;
        uint vramSize = platform.VramSize;
        uint aramSize = platform.AramSize;
        uint eramSize = _holly.GraphicsElanRamSize;
        if (_sh4.NativeMemoryBase == 0)
        {
            Trace.TraceWarning("Warning! nvmem is DISABLED (due to failure or not being built-in)");
            _sh4.AllocateNativeControlBlock();

            _sh4.MainRamRegion.Allocate(ramSize);
            _holly.VideoRam.Allocate(vramSize);
            _aica.RamRegion.Allocate(aramSize);
            _holly.GraphicsElanRam = eramSize == 0 ? null : (byte*)AllocatePages(eramSize);
        }
        else
        {
            Trace.TraceInformation("Info: nvmem is enabled");
            Trace.TraceInformation($"Info: p_sh4rcb: 0x{_sh4.NativeControlBlock:x} ram_base: 0x{_sh4.NativeMemoryBase:x}");
            uint vramStartOffset = RamStartOffset + ramSize;
            uint aramStartOffset = vramStartOffset + vramSize;
            uint eramStartOffset = aramStartOffset + aramSize;
            var mappings = new Sh4Machine.MemoryMapping[]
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
            _sh4.CreateMemoryMappings(mappings);
            _aica.RamRegion.SetRegion((byte*)(_sh4.NativeMemoryBase + 0x20000000), aramSize);
            _holly.VideoRam.SetRegion((byte*)(_sh4.NativeMemoryBase + 0x04000000), vramSize);
            _sh4.MainRamRegion.SetRegion((byte*)(_sh4.NativeMemoryBase + 0x0C000000), ramSize);
            _holly.GraphicsElanRam = eramSize == 0 ? null : (byte*)(_sh4.NativeMemoryBase + 0x0A000000);
        }

        _sh4.BindProtectedMemory(new Sh4MemoryWriteRegion(
            (nuint)_holly.VideoRamPointer, _holly.VideoRamSize, _holly.VideoRamMask,
            0x20000000, 4, _holly.GraphicsMemoryWriteLock,
            _holly.PrepareGraphicsMemoryWrite, _holly.PrepareGraphicsMemoryWriteLocked));
        _holly.BindGraphicsHostMemory(ProtectVram, UnprotectVram, _sh4.GetProtectedMemoryOffset);
        _sh4.BindNativeContext();
        _aica.RamRegion.Zero();
        _holly.VideoRam.Zero();
        _sh4.MainRamRegion.Zero();
        Trace.TraceInformation(
            $"BASE 0x{_sh4.NativeMemoryBase:x} RAM({ramSize / Megabyte} MB) 0x{(nuint)Unsafe.AsPointer(ref _sh4.MainRamRegion[0]):x} "
            + $"VRAM64({vramSize / Megabyte} MB) 0x{(nuint)_holly.VideoRamPointer:x} "
            + $"ARAM({aramSize / Megabyte} MB) 0x{(nuint)Unsafe.AsPointer(ref _aica.RamRegion[0]):x}");
    }

    public void ReleaseAddressSpace()
    {
        try
        {
            _sh4.UnbindNativeContext();
            if (_sh4.NativeMemoryBase != 0)
            {
                try
                {
                    _sh4.ReleaseMemoryMappings();
                }
                finally
                {
                    _sh4.NativeMemoryBase = 0;
                    _sh4.NativeControlBlock = 0;
                    _sh4.MainRamRegion.Free();
                    _holly.VideoRam.Free();
                    _aica.RamRegion.Free();
                    _holly.GraphicsElanRam = null;
                    _sh4.ClearMemoryMappings();
                    _sh4.BindProtectedMemory(default);
                }
            }
            else
            {
                UnprotectVram(0, _holly.VideoRamSize);
                TerminateMappings();
            }
        }
        finally
        {
            _holly.UnbindGraphicsHostMemory();
        }
    }

    private static nuint AllocatePages(nuint size) =>
        (nuint)NativeMemory.AlignedAlloc(size, (nuint)Environment.SystemPageSize);

    private static void FreePages(nuint pointer) => NativeMemory.AlignedFree((void*)pointer);

}
