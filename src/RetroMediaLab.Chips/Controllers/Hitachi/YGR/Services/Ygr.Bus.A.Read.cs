using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr{

    public ushort ABusReadWord(uint address)
    {
        if ((address & 0x7FFF) <= 0xFFF)
        {
            address &= 0x3F;
            switch (address)
            {
                case 0x00:
                case 0x02:
                    return ReadFifo();
                case 0x08:
                case 0x0A:
                    return _hirq;
                case 0x0C:
                case 0x0E:
                    return _hirqMask;
                case 0x18:
                case 0x1A:
                    return _rr1;
                case 0x1C:
                case 0x1E:
                    return _rr2;
                case 0x20:
                case 0x22:
                    return _rr3;
                case 0x24:
                case 0x26:
                    _mailboxStatus |= 2;
                    return _rr4;
                case 0x28:
                case 0x2A:
                    return _mpegRgb;
            }
        }

        Debug.Assert(false);
        return 0;
    }

    public uint ABusReadLong(uint address)
    {
        if ((address & 0x7FFF) <= 0xFFF)
        {
            address &= 0x3F;
            switch (address)
            {
                case 0x00:
                {
                    uint value = ReadFifo();
                    value <<= 16;
                    value |= ReadFifo();
                    return value;
                }
                case 0x08:
                    return ((uint)_hirq << 16) | _hirq;
                case 0x0C:
                    return ((uint)_hirqMask << 16) | _hirqMask;
                case 0x18:
                    return ((uint)_rr1 << 16) | _rr1;
                case 0x1C:
                    return ((uint)_rr2 << 16) | _rr2;
                case 0x20:
                    return ((uint)_rr3 << 16) | _rr3;
                case 0x24:
                    _mailboxStatus |= 2;
                    return ((uint)_rr4 << 16) | _rr4;
                case 0x28:
                    return ((uint)_mpegRgb << 16) | _mpegRgb;
            }
        }

        return 0;
    }
}
