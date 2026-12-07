namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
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
}
