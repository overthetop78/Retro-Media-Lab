using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private uint ReadDspGeneralSource(uint source)
    {
        if (source <= 7)
        {
            int bank = (int)(source & 3);
            _incrementFlags[bank] |= (int)((source >> 2) & 1);
            return _dsp.MD[bank, System.Runtime.CompilerServices.Unsafe.Add(ref _dspHardware.CT0, (int)(bank)) & 0x3F];
        }

        if (source == 9)
            return unchecked((uint)_dspHardware.ALU.L);
        if (source == 0xA)
            return (uint)((_dspHardware.ALU.All & 0x0000FFFFFFFF0000L) >> 16);
        return 0;
    }

    private void WriteDspD1Destination(uint destination, uint value)
    {
        switch (destination)
        {
            case 0:
                _dsp.MD[0, _dspHardware.CT0 & 0x3F] = value;
                _dspHardware.CT0++;
                _dspHardware.CT0 &= 0x3F;
                return;
            case 1:
                _dsp.MD[1, _dspHardware.CT1 & 0x3F] = value;
                _dspHardware.CT1++;
                _dspHardware.CT1 &= 0x3F;
                return;
            case 2:
                _dsp.MD[2, _dspHardware.CT2 & 0x3F] = value;
                _dspHardware.CT2++;
                _dspHardware.CT2 &= 0x3F;
                return;
            case 3:
                _dsp.MD[3, _dspHardware.CT3 & 0x3F] = value;
                _dspHardware.CT3++;
                _dspHardware.CT3 &= 0x3F;
                return;
            case 4:
                _dspHardware.RX = unchecked((int)value);
                return;
            case 5:
                _dspHardware.P.All = unchecked((int)value);
                return;
            case 6:
                _dspHardware.RA0 = value;
                return;
            case 7:
                _dspHardware.WA0 = value;
                return;
            case 0xA:
                _dspHardware.LOP = (ushort)(value & DspLoopMask);
                return;
            case 0xB:
                _dspHardware.TOP = unchecked((byte)value);
                return;
            case 0xC:
                _dspHardware.CT0 = (byte)(value & DspDataAddressMask);
                return;
            case 0xD:
                _dspHardware.CT1 = (byte)(value & DspDataAddressMask);
                return;
            case 0xE:
                _dspHardware.CT2 = (byte)(value & DspDataAddressMask);
                return;
            case 0xF:
                _dspHardware.CT3 = (byte)(value & DspDataAddressMask);
                return;
            default:
                break;
        }
    }

    private void WriteLoadImmediateDest(uint num, uint val)
    {
        switch (num)
        {
            case 0x0: // MC0
                _dsp.MD[0, _dspHardware.CT0 & 0x3F] = val;
                _dspHardware.CT0++;
                _dspHardware.CT0 &= 0x3f;
                return;
            case 0x1: // MC1
                _dsp.MD[1, _dspHardware.CT1 & 0x3F] = val;
                _dspHardware.CT1++;
                _dspHardware.CT1 &= 0x3f;
                return;
            case 0x2: // MC2
                _dsp.MD[2, _dspHardware.CT2 & 0x3F] = val;
                _dspHardware.CT2++;
                _dspHardware.CT2 &= 0x3f;
                return;
            case 0x3: // MC3
                _dsp.MD[3, _dspHardware.CT3 & 0x3F] = val;
                _dspHardware.CT3++;
                _dspHardware.CT3 &= 0x3f;
                return;
            case 0x4: // RX
                _dspHardware.RX = unchecked((int)val);
                return;
            case 0x5: // PL
                _dspHardware.P.All = unchecked((int)val);
                return;
            case 0x6: // RA0
                _dspHardware.RA0 = val & 0x1FFFFFF;
                return;
            case 0x7: // WA0
                _dspHardware.WA0 = val & 0x1FFFFFF;
                return;
            case 0xA: // LOP
                _dspHardware.LOP = (ushort)(val & DspLoopMask);
                return;
            case 0xC: // PC->TOP, PC
                _dspHardware.TOP = unchecked((byte)(_dspHardware.PC + 1));
                _dspHardware.JumpAddress = val;
                _dspHardware.JumpDelayed = 0;
                return;
            default:
                break;
        }
    }
}
