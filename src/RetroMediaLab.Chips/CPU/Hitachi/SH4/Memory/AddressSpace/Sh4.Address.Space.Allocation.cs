using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private nuint _ramBase;
    private nuint _recompilerControlBlock;

    internal nuint RecompilerControlBlock { get => _recompilerControlBlock; set => _recompilerControlBlock = value; }

    private static nuint AllocatePages(nuint size) =>
        (nuint)NativeMemory.AlignedAlloc(size, (nuint)Environment.SystemPageSize);

    private static void FreePages(nuint pointer) => NativeMemory.AlignedFree((void*)pointer);


    internal ref nuint NativeBaseStorage => ref _ramBase;
    internal ref nuint ControlBlockStorage => ref _recompilerControlBlock;
    internal void ClearMemoryMappings() => Array.Clear(MemoryInformation);
}
