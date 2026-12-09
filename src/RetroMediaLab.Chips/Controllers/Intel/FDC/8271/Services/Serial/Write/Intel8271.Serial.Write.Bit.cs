using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _writeHalfBit;
    private int _writeHalfDelay;
    private long _writeFraction;
    private int _writePulseAge;

    private void TickSerialWrite()
    {
        _writeFraction += _chipClockRatio;
        while (_writeFraction >= _ownerClockRatio && _serialPhase == SerialPhase.Writing)
        {
            _writeFraction -= _ownerClockRatio;
            if (_writePulseAge >= 0) _writePulseAge++;
            SetWriteData(false);
            if (_writeStopping)
            {
                if (_writePulseAge >= _writeGateDelayCycles) FinishSerialWrite();
                continue;
            }
            if (_writeHalfDelay > 0 && --_writeHalfDelay > 0) continue;
            if (_writeHalfBit == C.FmBitsPerWord)
            {
                if (!LoadSerialWriteWord()) return;
                _writeHalfBit = 0;
            }
            var bit = (_writeWord & (1 << (C.FmBitsPerWord - 1 - _writeHalfBit))) != 0;
            SetWriteData(bit);
            if (_serialPhase != SerialPhase.Writing) return;
            if (bit)
            {
                _writePulseAge = 0;
                if (_writeFinishRequested) _writeStopping = true;
            }
            _writeHalfBit++;
            _writeHalfDelay = C.ChipCyclesPerHalfBit;
            if (_writeHalfBit == C.FmBitsPerWord && _writePhase == WritePhase.FinishSector) _writeStopping = true;
        }
    }
}
