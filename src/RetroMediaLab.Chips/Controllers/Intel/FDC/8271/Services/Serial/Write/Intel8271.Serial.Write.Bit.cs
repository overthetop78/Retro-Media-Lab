using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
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
        uint generation = _sequencerGeneration;

        _writeFraction += _chipClockRatio;

        while (_writeFraction >= _ownerClockRatio &&
               _serialPhase == SerialPhase.Writing)
        {
            _writeFraction -= _ownerClockRatio;

            if (_writePulseAge >= 0)
                _writePulseAge++;

            SetWriteData(false);

            if (generation != _sequencerGeneration ||
                _serialPhase != SerialPhase.Writing)
                return;

            if (_writeStopping)
            {
                if (_writePulseAge >= _writeGateDelayCycles)
                {
                    FinishSerialWrite();

                    if (generation != _sequencerGeneration)
                        return;
                }

                continue;
            }

            if (_writeHalfDelay > 0 &&
                --_writeHalfDelay > 0)
                continue;

            if (_writeHalfBit == Intel8271Constants.FmBitsPerWord)
            {
                if (!LoadSerialWriteWord() ||
                    generation != _sequencerGeneration ||
                    _serialPhase != SerialPhase.Writing)
                    return;

                _writeHalfBit = 0;
            }

            bool bit = (_writeWord &
                (1 << (Intel8271Constants.FmBitsPerWord - 1 - _writeHalfBit))) != 0;

            SetWriteData(bit);

            if (generation != _sequencerGeneration ||
                _serialPhase != SerialPhase.Writing)
                return;

            if (bit)
            {
                _writePulseAge = 0;

                if (_writeFinishRequested)
                    _writeStopping = true;
            }

            _writeHalfBit++;
            _writeHalfDelay = Intel8271Constants.ChipCyclesPerHalfBit;

            if (_writeHalfBit == Intel8271Constants.FmBitsPerWord &&
                _writePhase == WritePhase.FinishSector)
            {
                _writeStopping = true;
            }
        }
    }
}
