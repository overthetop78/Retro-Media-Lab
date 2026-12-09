namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private int FindLine(uint address)
    {
        int set = (int)(address >> 4 & 63); uint tag = address >> 10;
        // Same four-way lookup order as ares Cache::read; no byte-level lookup.
        int line = 192 + set; if (_valid[line] != 0 && _tags[line] == tag) return line;
        line = 128 + set; if (_valid[line] != 0 && _tags[line] == tag) return line;
        if ((_io[0x92] & 8) != 0) return -1;
        line = 64 + set; if (_valid[line] != 0 && _tags[line] == tag) return line;
        if (_valid[set] != 0 && _tags[set] == tag) return set;
        return -1;
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void TouchCacheLine(int line)
    {
        int set = line & 63;
        int lru = _lru[set];
        _lru[set] = (byte)((line >> 6) switch
        {
            0 => lru & 0x07,
            1 => (lru & 0x39) | 0x20,
            2 => (lru & 0x3e) | 0x14,
            _ => lru | 0x0b
        });
    }

    private int ReplacementWay(int set)
    {
        int lru = _lru[set];
        if ((_io[0x92] & 8) != 0) return (lru & 1) != 0 ? 2 : 3;
        if ((lru & 0x38) == 0x38) return 0;
        if ((lru & 0x26) == 0x06) return 1;
        if ((lru & 0x15) == 0x01) return 2;
        return 3;
    }
}
