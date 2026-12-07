using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int LoadCacheLine(uint physical)
    {
        _fetchMapVersion++;
        int set = (int)(physical >> 4 & 63), first = (_io[0x92] & 8) != 0 ? 2 : 0;
        int way = first + _lru[set] % (4 - first); _lru[set] = (byte)((_lru[set] + 1) & 3);
        int line = way * 64 + set;
        uint start = physical & 0x1ffffff0;
        // ares SH7604 Cache::read: fill a cache line with four long accesses.
        for (int i = 0; i < 16; i += 4)
            BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(line * 16 + i, 4), _external.Fetch32(start + (uint)i));
        _tags[line] = physical >> 10; _valid[line] = 1; _codeVersions[line]++;
        return line;
    }
}
