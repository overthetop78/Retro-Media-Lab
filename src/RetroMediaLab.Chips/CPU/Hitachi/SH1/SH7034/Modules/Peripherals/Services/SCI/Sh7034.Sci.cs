using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private readonly SerialChannel[] _sci = new SerialChannel[2];
    private void InitializeSci()
    {
        Array.Clear(_sci);
        for (int channel = 0; channel < 2; channel++)
        {
            _sci[channel].Smr = 0;
            _sci[channel].Brr = 0xFF;
            _sci[channel].Scr = 0;
            _sci[channel].Tdr = 0xFF;
            _sci[channel].Ssr = 0x84;
            _sci[channel].Rdr = 0;
        }
    }
}
