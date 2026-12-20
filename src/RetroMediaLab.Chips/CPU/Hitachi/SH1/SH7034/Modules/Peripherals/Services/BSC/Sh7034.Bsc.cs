using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private BusStateController _bsc;
    private ref ushort BusRegister(uint offset)
    {
        switch (offset)
        {
            case 0x00:
                return ref _bsc.Bcr;
            case 0x02:
                return ref _bsc.Wcr1;
            case 0x04:
                return ref _bsc.Wcr2;
            case 0x06:
                return ref _bsc.Wcr3;
            case 0x08:
                return ref _bsc.Dcr;
            case 0x0A:
                return ref _bsc.Pcr;
            case 0x0C:
                return ref _bsc.Rcr;
            case 0x0E:
                return ref _bsc.Rtcsr;
            case 0x10:
                return ref _bsc.Rtcnt;
            case 0x12:
                return ref _bsc.Rtcor;
        }

        throw new NotSupportedException($"SH-1 bus register at offset 0x{offset:X}.");
    }
}
