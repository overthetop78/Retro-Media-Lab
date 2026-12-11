using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static nuint _ramBase;
    private static nuint _recompilerControlBlock;

    internal nuint RecompilerControlBlock { get => _recompilerControlBlock; set => _recompilerControlBlock = value; }

    private static nuint AllocatePages(nuint size) =>
        (nuint)NativeMemory.AlignedAlloc(size, (nuint)Environment.SystemPageSize);

    private static void FreePages(nuint pointer) => NativeMemory.AlignedFree((void*)pointer);


    internal static ref nuint NativeBaseStorage => ref _ramBase;
    internal static ref nuint ControlBlockStorage => ref _recompilerControlBlock;
    internal static void ClearMemoryMappings() => Array.Clear(MemoryInformation);
}
