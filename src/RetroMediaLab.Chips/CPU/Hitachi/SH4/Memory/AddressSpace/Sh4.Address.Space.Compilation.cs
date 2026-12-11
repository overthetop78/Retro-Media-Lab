using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
#if !SH4_DYNAREC_NONE
    internal static void ResetBlockPointers()
    {
        uint size = (uint)(Sh4ContextLayout.FpcbSize * sizeof(nuint));
        if (_ramBase != 0 && !OperatingSystem.IsWindows())
            Sh4VirtualMemory.ResetMemory(_recompilerControlBlock, size);
        else
        {
            if (_ramBase != 0)
                Sh4VirtualMemory.AllocateOnDemandPage(_recompilerControlBlock, size);
            Sh4RecompilerDriver.FillAddressSpaceBlockPointers(new Sh4RecompilerControlBlock(_recompilerControlBlock).BlockPointers);
        }
    }

    internal bool BlockManagerLockedWrite(nuint address)
    {
        if (_ramBase == 0)
            return false;

        nuint start = _recompilerControlBlock;
        nuint end = start + (nuint)Sh4ContextLayout.FpcbSize * (nuint)sizeof(nuint);
        if (address >= start && address < end)
        {
            uint pageSize = (uint)Environment.SystemPageSize;
            nuint aligned = address & ~((nuint)pageSize - 1);
            Sh4VirtualMemory.AllocateOnDemandPage(aligned, pageSize);
            Sh4RecompilerDriver.FillAddressSpaceBlockPointers(new Span<nuint>((void*)aligned, (int)(pageSize / sizeof(nuint))));
            return true;
        }
        return false;
    }
#endif


    internal nuint ReadConstant(uint address, out bool isMemory, int size)
    {
        uint page = address >> 24;
        nuint mapping = MemoryInformation[page];
        nuint pointer = mapping & ~(nuint)HandlerMax;
        if (pointer == 0)
        {
            isMemory = false;
            switch (size)
            {
                case 1:
                    return NativeReadEntries8[(int)mapping];
                case 2:
                    return NativeReadEntries16[(int)mapping];
                case 4:
                    return NativeReadEntries32[(int)mapping];
                default:
                    Sh4HostRuntime.Die("Invalid size");
                    return 0;
            }
        }

        isMemory = true;
        int shift = (int)(mapping & HandlerMax);
        address <<= shift;
        address >>= shift;
        return pointer + address;
    }

    internal nuint WriteConstant(uint address, out bool isMemory, int size)
    {
        uint page = address >> 24;
        nuint mapping = MemoryInformation[page];
        nuint pointer = mapping & ~(nuint)HandlerMax;
        if (pointer == 0)
        {
            isMemory = false;
            switch (size)
            {
                case 1:
                    return NativeWriteEntries8[(int)mapping];
                case 2:
                    return NativeWriteEntries16[(int)mapping];
                case 4:
                    return NativeWriteEntries32[(int)mapping];
                default:
                    Sh4HostRuntime.Die("Invalid size");
                    return 0;
            }
        }

        isMemory = true;
        int shift = (int)(mapping & HandlerMax);
        address <<= shift;
        address >>= shift;
        return pointer + address;
    }


}

#if !SH4_DYNAREC_NONE
internal sealed unsafe partial class Sh4RecompilerDriver
{
    internal static void FillAddressSpaceBlockPointers(Span<nuint> entries) => entries.Fill(_failedToFindBlock);
}
#endif
