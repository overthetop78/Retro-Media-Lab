using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void ResetCodeTracking()
    {
        Array.Clear(_compiledCacheWords); _codeEpochCounter++;
    }

    private void MarkCode(uint address, int length)
    {
        if (length <= 0) return;
        if ((address >> 29) == 6)
        {
            while (length > 0)
            {
                int offset = (int)(address & 4095), bytes = Math.Min(length, 16 - (offset & 15));
                MarkCacheWords(offset >> 4, offset & 15, bytes);
                address += (uint)bytes; length -= bytes;
            }
            return;
        }
        if (address >= 0x40000000) return;
        if (_memoryMode == Sh7095MemoryMode.Cached && address < 0x20000000 && (_io[0x92] & 1) != 0)
        {
            while (length > 0 && address < 0x20000000)
            {
                int offset = (int)(address & 15), bytes = Math.Min(length, 16 - offset);
                int line = FindLine(address & Sh7095Constants.PhysicalAddressMask);
                if (line >= 0)
                {
                    if (_physicalBus is not null && IsLittleEndianCacheAddress(address))
                    {
                        for (int i = 0; i < bytes; i += 2) MarkCacheWords(line, (offset + i) ^ 2, Math.Min(2, bytes - i));
                    }
                    else MarkCacheWords(line, offset, bytes);
                }
                else if ((_io[0x92] & 2) != 0) _external.MarkCode(address & Sh7095Constants.PhysicalAddressMask, bytes);
                address += (uint)bytes; length -= bytes;
            }
            if (length == 0) return;
        }
        _external.MarkCode(address & Sh7095Constants.PhysicalAddressMask, length);
    }

    private void MarkCacheWords(int line, int byteOffset, int length)
    {
        int first = byteOffset >> 1, last = (byteOffset + length - 1) >> 1;
        _compiledCacheWords[line] |= (byte)(((1 << (last - first + 1)) - 1) << first);
    }
}
