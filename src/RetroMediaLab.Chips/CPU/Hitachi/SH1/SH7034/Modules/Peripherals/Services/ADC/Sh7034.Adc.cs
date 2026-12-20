using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using static RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts.Sh7034State;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>
{
    private AnalogToDigitalConverter _adc;
    private ushort ReadAdcWord(uint offset) => offset switch
    {
        0 => _adc.Addra,
        2 => _adc.Addrb,
        4 => _adc.Addrc,
        6 => _adc.Addrd,
        8 => (ushort)((_adc.Adcsr << 8) | _adc.Adcr),
        _ => throw new NotSupportedException($"SH-1 A/D word read at offset 0x{offset:X}.")};
}
