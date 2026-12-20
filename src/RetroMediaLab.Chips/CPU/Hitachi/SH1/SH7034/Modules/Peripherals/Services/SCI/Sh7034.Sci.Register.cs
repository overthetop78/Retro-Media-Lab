using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private static byte ReadSciByte(in SerialChannel channel, uint offset)
    {
        switch (offset)
        {
            case 0:
                return channel.Smr;
            case 1:
                return channel.Brr;
            case 2:
                return channel.Scr;
            case 3:
                return channel.Tdr;
            case 4:
                return channel.Ssr;
            case 5:
                return channel.Rdr;
        }

        Debug.Fail("Unknown SH-1 SCI byte register.");
        return 0;
    }

    private void WriteSciByte(uint offset, byte data)
    {
        switch (offset)
        {
            case 0:
                _sci[0].Smr = data;
                return;
            case 1:
                _sci[0].Brr = data;
                return;
            case 2:
                _sci[0].Scr = data;
                if ((data & SciTe) == 0)
                    _sci[0].Ssr |= SciTend;
                return;
            case 3:
                _sci[0].Tdr = data;
                if (_sci[0].TsrCounter == 0)
                {
                    _sci[0].Tsr = data;
                    _sci[0].TsrCounter = 8;
                    _sci[0].Ssr |= SciTdre;
                }
                else
                {
                    _sci[0].TdrWritten = true;
                    _sci[0].Ssr &= unchecked((byte)~SciTdre);
                }

                return;
            case 4:
                if (data == 0)
                {
                    bool clearTe = (_sci[0].Ssr & SciTdre) != 0;
                    _sci[0].Ssr &= 6;
                    if (clearTe)
                        _sci[0].Ssr &= unchecked((byte)~SciTend);
                }
                else
                    Debug.Fail("SH-1 SCI0 status accepts only a zero byte.");
                return;
            case 5:
            case 6:
            case 7:
                return;
            case 8:
                _sci[1].Smr = data;
                return;
            case 9:
                _sci[1].Brr = data;
                return;
            case 0xA:
                _sci[1].Scr = data;
                return;
            case 0xB:
                _sci[1].Tdr = data;
                _sci[1].TdrWritten = true;
                return;
            case 0xC:
                if (data == 0)
                    _sci[1].Ssr = data;
                return;
            case 0xD:
                return;
        }

        Debug.Fail("Unknown SH-1 SCI byte register.");
    }

    private static ushort ReadSciWord(in SerialChannel channel, uint offset)
    {
        switch (offset)
        {
            case 0:
                return (ushort)((channel.Smr << 8) | channel.Brr);
            case 2:
                return (ushort)((channel.Scr << 8) | channel.Tdr);
            case 4:
                return (ushort)((channel.Ssr << 8) | channel.Rdr);
        }

        Debug.Fail("Unknown SH-1 SCI word register.");
        return 0;
    }

    private static void WriteSciWord(ref SerialChannel channel, uint offset, ushort data)
    {
        switch (offset)
        {
            case 0:
                channel.Smr = (byte)(data >> 8);
                channel.Brr = (byte)(data & 0xFF);
                return;
            case 2:
                channel.Scr = (byte)(data >> 8);
                channel.Tdr = (byte)(data & 0xFF);
                return;
            case 4:
                channel.Ssr = (byte)(data >> 8);
                return;
        }

        Debug.Fail("Unknown SH-1 SCI word register.");
    }
}
