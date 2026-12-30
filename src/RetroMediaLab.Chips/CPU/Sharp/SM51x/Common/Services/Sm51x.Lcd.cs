using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Services;

internal sealed partial class Sm51xCore
{
    private void UpdateLcd()
    {
        var enabled = (_backplate & 1) != 0 && !_bleeder;
        if (_model == Sm51xModel.Sm512)
            for (var cell = 0; cell < 16; cell++)
                _pins.WriteLcd(3, cell, enabled ? _ram[80 + cell] : (byte)0);
        for (var bank = 0; bank < 2; bank++)
            for (var cell = 0; cell < 16; cell++)
                _pins.WriteLcd(bank, cell, enabled ? _ram[96 + bank * 16 + cell] : (byte)0);
        var blink = (_divider & 0x4000) != 0 ? _blink : 0;
        _pins.WriteLcd(2, 0, enabled ? (byte)(_lcdL & ~blink) : (byte)0);
        _pins.WriteLcd(2, 1, enabled ? (byte)_lcdX : (byte)0);
    }
}
