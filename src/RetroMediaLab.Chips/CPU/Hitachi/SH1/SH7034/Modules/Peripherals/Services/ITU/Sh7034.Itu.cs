using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private readonly Sh7034State _itu = new();
    internal void InitializeItu()
    {
        _itu.Tstr = 0xE0;
        _itu.Tsnc = 0xE0;
        _itu.Tmdr = 0x80;
        _itu.Tfcr = 0xC0;
        _itu.Tocr = 0xFF;
        for (int index = 0; index < 5; index++)
        {
            ref TimerChannel timer = ref _itu.Channels[index];
            timer.Tcr = 0x80;
            timer.Tior = 0x88;
            timer.Tier = 0xF8;
            timer.Tsr = 0xF8;
            timer.Tcnt = 0;
            timer.Gra = 0xFF;
            timer.Grb = 0xFF;
            timer.Bra = 0xFF;
            timer.Brb = 0xFF;
        }
    }
}
