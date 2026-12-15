using RetroMediaLab.Chips.Controllers.Hitachi.YGR;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;


public sealed partial class Ygr{

    public byte Sh1ReadByte(uint address)
    {
        Debug.Assert(false);
        return 0;
    }

    public ushort Sh1ReadWord(uint address)
    {
        if ((address & 0xF00000) == 0x100000)
            return readMpegWord(address);

        switch (address & 0xFFFF)
        {
            case 0: return ReadFifo();
            case 2: return _transferControl;
            case 4: return _mailboxStatus;
            case 0x06: return _cdIrqFlags;
            case 8: return _unknown;
            case 0x0A: return _hirqMask;
            case 0x10: return _cr1;
            case 0x12: return _cr2;
            case 0x14: return _cr3;
            case 0x16: return _cr4;
            case 0x1A: return _register1A;
            case 0x1C: return _register1C;
        }

        Debug.Assert(false);
        return 0;
    }

    public uint Sh1ReadLong(uint address) => 0;
}
