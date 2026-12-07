namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private uint ReadAddressArray(uint address)
    {
        int line = (int)(_io[0x92] >> 6) * 64 + (int)(address >> 4 & 63);
        return _tags[line] << 10 | (uint)_lru[line & 63] << 4 | (uint)_valid[line] << 2;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteAddressArray(uint address, uint value = 0)
    {
        int line = ((int)(_io[0x92] >> 6) * 64) + (int)(address >> 4 & 63);
        _lru[line & 63] = (byte)((value >> 4) & 63);
        _fetchMapVersion++; _tags[line] = address >> 10 & 0x7ffff; _valid[line] = (byte)((address >> 2) & 1);
    }
}
