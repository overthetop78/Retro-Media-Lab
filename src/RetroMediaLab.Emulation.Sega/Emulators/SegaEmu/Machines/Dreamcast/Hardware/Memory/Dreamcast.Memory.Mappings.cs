using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    public bool ReserveAddressSpace()
    {
        if (_sh4.NativeMemoryBase != 0)
            return true;

        _sh4.ReserveHostAddressSpace(_sh4.MaximumRamSize + MaximumVramSize + MaximumAramSize);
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
        if (_sh4.NativeMemoryBase == 0)
        {
            Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.NativeMemoryMappingDisabled));
            _sh4.AllocateNativeControlBlock();

            _sh4.MainRamRegion.Allocate(ramSize);
            _holly.VideoRam.Allocate(vramSize);
            _aica.RamRegion.Allocate(aramSize);
        }
        else
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.NativeMemoryMappingEnabled));
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryNativePointers, _sh4.NativeControlBlock, _sh4.NativeMemoryBase));
            uint vramStartOffset = RamStartOffset + ramSize;
            uint aramStartOffset = vramStartOffset + vramSize;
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
                new() { StartAddress = 0x0A000000, EndAddress = 0x0C000000 },
                new() { StartAddress = 0x0C000000, EndAddress = 0x10000000, MemoryOffset = RamStartOffset, MemorySize = ramSize, AllowWrites = true },
                new() { StartAddress = 0x10000000, EndAddress = 0x20000000 },
                new() { StartAddress = 0x20000000, EndAddress = 0x20800000, MemoryOffset = aramStartOffset, MemorySize = aramSize, AllowWrites = true }
            };
            _sh4.CreateMemoryMappings(mappings);
            _aica.RamRegion.SetRegion((byte*)(_sh4.NativeMemoryBase + 0x20000000), aramSize);
            _holly.VideoRam.SetRegion((byte*)(_sh4.NativeMemoryBase + 0x04000000), vramSize);
            _sh4.MainRamRegion.SetRegion((byte*)(_sh4.NativeMemoryBase + 0x0C000000), ramSize);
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
        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryRegionPointers,
            _sh4.NativeMemoryBase, ramSize / Megabyte, (nuint)Unsafe.AsPointer(ref _sh4.MainRamRegion[0]),
            vramSize / Megabyte, (nuint)_holly.VideoRamPointer,
            aramSize / Megabyte, (nuint)Unsafe.AsPointer(ref _aica.RamRegion[0])));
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

    private static void FreePages(nuint pointer) => NativeMemory.AlignedFree((void*)pointer);

}
