using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Constants;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Services;

internal sealed partial class Sm51xCore
{
    private void AdvanceClock(int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            _divider = (_divider + 1) & Sm51xConstants.DividerMask;
            if (_divider == 0) _secondPending = true;
            if (++_lcdTicks == Sm51xConstants.LcdPeriod) { _lcdTicks = 0; UpdateLcd(); }
            if (_model == Sm51xModel.Sm510)
            {
                var output = _r & 3;
                if (_rMask >= 0)
                {
                    var phase = (_divider >> _rMask) & 1;
                    output &= phase | ((phase << 1) ^ 2);
                }
                WriteR(output);
            }
            else ClockMelody();
        }
    }

    private void ClockMelody()
    {
        var command = _program.MelodyAt(_melodyAddress) & 63;
        var note = command & 15;
        var output = 0;
        if (note is >= 2 and <= 13)
        {
            output = _melodyEnabled ? _melodyDuty & 1 : 0;
            var length = Sm51xConstants.ToneCycles[(_melodyDuty << 4) | note] << ((~command >> 4) & 1);
            if (++_melodyCount >= length) { _melodyCount = 0; _melodyDuty = (_melodyDuty + 1) & 3; }
        }
        else if (note == 1) _melodyEnded = true;
        if ((_divider & 127) == 0)
        {
            _melodyStep = (_melodyStep + 1) & ((command & 32) != 0 ? 31 : 15);
            if (_melodyStep == 0) _melodyAddress = (_melodyAddress + 1) & 255;
        }
        WriteR(output);
    }

    private void WriteR(int value)
    {
        if (_rOutput == value) return;
        _rOutput = value; _pins.WriteR((byte)value);
    }
}
