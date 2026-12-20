using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    public void Initialize()
    {
        Array.Clear(_itu.Ram);
        Array.Clear(_itu.Channels);
        Array.Clear(_dmac);
        _dmaor = 0;
        _intc = default;
        InitializeSci();
        _adc = new AnalogToDigitalConverter
        {
            Addra = 0,
            Addrb = 0,
            Addrc = 0,
            Addrd = 0,
            Adcsr = 0,
            Adcr = 0x7F
        };
        InitializeItu();
        InitializeIntc();
        _ubc = default;
        _bsc = default;
        _standbyControl = 0;
        _padr = 0;
        _pcdr = 0;
        _pfc = new PortFunctionController
        {
            Pacr1 = 0x3302,
            Pacr2 = 0xFF95
        };
        _cascr = 0x5FFF;
        _tpc = new TimingPatternController
        {
            Tpmr = 0xF0,
            Tpcr = 0xFF
        };
        clearExternalMemory();
        _pbdr = 0x040C;
    }
}
