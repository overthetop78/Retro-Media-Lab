using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr{

    public void ABusWriteWord(uint address, ushort value)
    {
        if ((address & 0x7FFF) <= 0xFFF)
        {
            address &= 0x3F;
            switch (address)
            {
                case 0x00:
                    if ((_transferControl & 1) != 0)
                        WriteFifo(value);
                    break;
                case 0x08:
                case 0x0A:
                    _hirq &= value;
                    return;
                case 0x0C:
                case 0x0E:
                    _hirqMask = value;
                    return;
                case 0x18:
                case 0x1A:
                    _cr1 = value;
                    return;
                case 0x1C:
                case 0x1E:
                    _cr2 = value;
                    return;
                case 0x20:
                case 0x22:
                    _cr3 = value;
                    return;
                case 0x24:
                case 0x26:
                    _cr4 = value;
                    sendSh1Interrupt(70, (readSh1InterruptPriorityB() >> 4) & 0xF);
                    return;
                case 0x28:
                case 0x2A:
                    _mpegRgb = value;
                    return;
            }
        }
    }

    public void ABusWriteLong(uint address, uint value)
    {
        if ((address & 0x7FFF) <= 0xFFF)
        {
            address &= 0x3F;
            switch (address)
            {
                case 0x00:
                    if ((_transferControl & 1) != 0)
                    {
                        WriteFifo((ushort)(value >> 16));
                        WriteFifo(unchecked((ushort)value));
                    }
                    break;
                case 0x0C:
                    _hirqMask = unchecked((ushort)value);
                    break;
                case 0x18000:
                    break;
            }
        }
    }
}
