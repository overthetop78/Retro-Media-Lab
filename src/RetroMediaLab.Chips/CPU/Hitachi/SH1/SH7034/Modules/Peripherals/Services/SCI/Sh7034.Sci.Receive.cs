using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private void ReceiveSerialBit(int bit, int channel)
    {
        ref SerialChannel serial = ref _sci[channel];
        serial.Rsr = unchecked((byte)((serial.Rsr << 1) | bit));
        serial.RsrCounter++;
        if (serial.RsrCounter == 8)
        {
            serial.RsrCounter = 0;
            serial.Rdr = serial.Rsr;
            serial.Rsr = 0;
            serial.Ssr |= SciRdrf;
            if ((_sci[0].Scr & SciRie) != 0)
                sendInterrupt(101, Iprd & 0xF);
        }
    }
}
