using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private TimingPatternController _tpc;
    private ref byte TpcRegister(uint offset)
    {
        switch (offset)
        {
            case 0:
                return ref _tpc.Tpmr;
            case 1:
                return ref _tpc.Tpcr;
            case 2:
                return ref _tpc.Nderb;
            case 3:
                return ref _tpc.Ndera;
            case 4 or 6:
                return ref _tpc.Ndrb;
            case 5 or 7:
                return ref _tpc.Ndra;
        }

        throw new NotSupportedException($"SH-1 TPC register at offset 0x{offset:X}.");
    }
}
