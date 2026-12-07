using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteCacheControl(byte value)
    {
        _fetchMapVersion++;
        byte next = (byte)(value & 0xcf);
        if (_memoryMode == Sh7095MemoryMode.DirectMapped && ((_io[0x92] ^ next) & 3) != 0) Cpu.ClearCodeCache();
        if ((value & 0x10) != 0) Array.Clear(_valid); _io[0x92] = next;
    }
}
