using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int LoadCacheLine(uint physical, Sh7095BusCycleType type = Sh7095BusCycleType.DataRead)
    {
        _fetchMapVersion++;
        int set = (int)(physical >> 4 & 63);
        int way = ReplacementWay(set);
        int line = way * 64 + set;
        uint start = physical & 0x1ffffff0;
        int first = (int)((physical + 4) & 12);
        if (_physicalBus is not null && IsPhysicalAddress(physical))
        {
            ReadPhysicalBus(start + (uint)first, 16, type);
            ref var data = ref _busTransaction;
            for (int i = 0; i < 4; i++)
            {
                uint word = i switch { 0 => data.Data0, 1 => data.Data1, 2 => data.Data2, _ => data.Data3 };
                if (data.LittleEndian) word = BinaryPrimitives.ReverseEndianness(word);
                BinaryPrimitives.WriteUInt32BigEndian(_cache.AsSpan(line * 16 + ((first + i * 4) & 15), 4), word);
            }
        }
        else LoadLogicalCacheLine(start, first, line);
        _tags[line] = physical >> 10; _valid[line] = 1; _codeVersions[line]++;
        TouchCacheLine(line);
        return line;
    }
}
