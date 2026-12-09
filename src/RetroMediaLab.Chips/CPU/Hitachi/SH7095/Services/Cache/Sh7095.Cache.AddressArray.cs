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
        int set = (int)((address >> 4) & 63);
        int line = ((_io[0x92] >> 6) << 6) + set;
        _lru[set] = (byte)((value >> 4) & 63);
        uint tag = (address >> 10) & 0x7ffff;
        byte valid = (byte)((address >> 2) & 1);
        if (_tags[line] == tag && _valid[line] == valid) return;
        _tags[line] = tag; _valid[line] = valid;
        _fetchMapVersion++;
    }
}
