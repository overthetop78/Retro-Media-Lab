using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private int TransmitSerialBit(int channel)
    {
        ref SerialChannel serial = ref _sci[channel];
        int bit = serial.Tsr & 1;
        if (serial.TsrCounter != 0)
        {
            serial.Tsr >>= 1;
            serial.TsrCounter--;
        }

        if (serial.TsrCounter == 0)
        {
            if (serial.TdrWritten)
            {
                serial.Tsr = serial.Tdr;
                serial.TsrCounter = 8;
                serial.TdrWritten = false;
                serial.Ssr |= SciTdre;
            }
            else
                serial.Ssr |= SciTend;
            Debug.Assert((_sci[0].Scr & SciTie) == 0);
        }

        return bit;
    }
}
