using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
#if RML_DYNAREC_COUNTERS
    internal ulong CachePurgeCommands { get; private set; }
    internal ulong CacheModeInvalidations { get; private set; }
#endif
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteCacheControl(byte value)
    {
        byte previous = _io[0x92];
        byte next = (byte)(value & 0xcf);
        bool purge = (value & 0x10) != 0;
        if (((previous ^ next) & 0x0f) != 0 || purge) _fetchMapVersion++;
        if (_memoryMode == Sh7095MemoryMode.DirectMapped && ((previous ^ next) & 3) != 0)
        {
#if RML_DYNAREC_COUNTERS
            CacheModeInvalidations++;
#endif
            Cpu.ClearCodeCache();
        }
        if (purge)
        {
#if RML_DYNAREC_COUNTERS
            CachePurgeCommands++;
#endif
            Array.Clear(_valid);
            Array.Clear(_lru);
        }
        _io[0x92] = next;
    }
}
