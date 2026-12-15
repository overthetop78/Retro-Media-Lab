using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr{

    public void Sh1WriteByte(uint address, byte value)
    {
        Debug.Assert(false);
    }

    public void Sh1WriteWord(uint address, ushort value)
    {
        if ((address & 0xF00000) == 0x100000)
        {
            writeMpegWord(address, value);
            return;
        }

        switch (address & 0xFFFF)
        {
            case 0:
                WriteFifo(value);
                return;
            case 2:
                if ((value & 2) != 0)
                {
                    _fifoReadPointer = 0;
                    _fifoWritePointer = 0;
                    _fifoCount = 0;
                }
                _transferControl = value;
                return;
            case 4:
                _mailboxStatus = value;
                return;
            case 0x06:
                _cdIrqFlags = value;
                return;
            case 8:
                _unknown = (ushort)(value & 3);
                return;
            case 0x0A:
                _hirqMask = (ushort)(value & 0x70);
                return;
            case 0x0C:
                Register0C = value;
                return;
            case 0x10:
                _rr1 = value;
                return;
            case 0x12:
                _rr2 = value;
                return;
            case 0x14:
                _rr3 = value;
                return;
            case 0x16:
                _rr4 = value;
                return;
            case 0x1E:
                _hirq |= value;
                return;
            case 0x1A:
                _register1A = value;
                return;
        }

        Debug.Assert(false);
    }

    public void Sh1WriteLong(uint address, uint value) { }
}
