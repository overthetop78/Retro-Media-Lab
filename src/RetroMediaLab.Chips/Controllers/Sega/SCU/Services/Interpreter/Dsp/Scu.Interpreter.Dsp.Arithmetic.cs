using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{
    private uint ReadDspGeneralSource(uint source)
    {
        if (source <= 7)
        {
            int bank = (int)(source & 3);
            _incrementFlags[bank] |= (int)((source >> 2) & 1);
            return _dsp.MD[bank, _dsp.CT[bank] & 0x3F];
        }

        if (source == 9)
            return unchecked((uint)_dsp.ALU.L);
        if (source == 0xA)
            return (uint)((_dsp.ALU.All & 0x0000FFFFFFFF0000L) >> 16);
        return 0;
    }

    private void WriteDspD1Destination(uint destination, uint value)
    {
        switch (destination)
        {
            case 0:
                _dsp.MD[0, _dsp.CT[0] & 0x3F] = value;
                _dsp.CT[0]++;
                _dsp.CT[0] &= 0x3F;
                return;
            case 1:
                _dsp.MD[1, _dsp.CT[1] & 0x3F] = value;
                _dsp.CT[1]++;
                _dsp.CT[1] &= 0x3F;
                return;
            case 2:
                _dsp.MD[2, _dsp.CT[2] & 0x3F] = value;
                _dsp.CT[2]++;
                _dsp.CT[2] &= 0x3F;
                return;
            case 3:
                _dsp.MD[3, _dsp.CT[3] & 0x3F] = value;
                _dsp.CT[3]++;
                _dsp.CT[3] &= 0x3F;
                return;
            case 4:
                _dsp.RX = unchecked((int)value);
                return;
            case 5:
                _dsp.P.All = unchecked((int)value);
                return;
            case 6:
                _dsp.RA0 = value;
                return;
            case 7:
                _dsp.WA0 = value;
                return;
            case 0xA:
                _dsp.LOP = unchecked((ushort)value);
                return;
            case 0xB:
                _dsp.TOP = unchecked((byte)value);
                return;
            case 0xC:
                _dsp.CT[0] = unchecked((byte)value);
                return;
            case 0xD:
                _dsp.CT[1] = unchecked((byte)value);
                return;
            case 0xE:
                _dsp.CT[2] = unchecked((byte)value);
                return;
            case 0xF:
                _dsp.CT[3] = unchecked((byte)value);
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
                _dsp.MD[0, _dsp.CT[0] & 0x3F] = val;
                _dsp.CT[0]++;
                _dsp.CT[0] &= 0x3f;
                return;
            case 0x1: // MC1
                _dsp.MD[1, _dsp.CT[1] & 0x3F] = val;
                _dsp.CT[1]++;
                _dsp.CT[1] &= 0x3f;
                return;
            case 0x2: // MC2
                _dsp.MD[2, _dsp.CT[2] & 0x3F] = val;
                _dsp.CT[2]++;
                _dsp.CT[2] &= 0x3f;
                return;
            case 0x3: // MC3
                _dsp.MD[3, _dsp.CT[3] & 0x3F] = val;
                _dsp.CT[3]++;
                _dsp.CT[3] &= 0x3f;
                return;
            case 0x4: // RX
                _dsp.RX = unchecked((int)val);
                return;
            case 0x5: // PL
                _dsp.P.All = val;
                return;
            case 0x6: // RA0
                _dsp.RA0 = val & 0x1FFFFFF;
                return;
            case 0x7: // WA0
                _dsp.WA0 = val & 0x1FFFFFF;
                return;
            case 0xA: // LOP
                _dsp.LOP = unchecked((ushort)val);
                return;
            case 0xC: // PC->TOP, PC
                _dsp.TOP = unchecked((byte)(_dsp.PC + 1));
                _dsp.JumpAddress = val;
                _dsp.JumpDelayed = false;
                return;
            default: break;
        }
    }

}
