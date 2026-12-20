using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _unloadCount;

    private void OnIndexPulse()
    {
        bool wasIdle = _phase == Phase.Idle;

        SerialIndexPulse();

        if (!wasIdle ||
            _phase != Phase.Idle ||
            _unloadCount == 0 ||
            _unloadCount == Intel8271Constants.UnloadForever)
        {
            return;
        }

        if (--_unloadCount == 0)
            UnloadHead();
    }


    private void BeginFormatAtIndex()
    {
        _serialPhase = SerialPhase.Writing;
        PublishDriveControl((byte)(_driveOutput | Intel8271Constants.OutputWriteEnable));
        _writePhase = _parameters[3] == 0 ? WritePhase.Gap1 : WritePhase.Gap5;
        _writeRun = _parameters[3] == 0 ? _parameters[4] : _parameters[3];
        _writeHalfBit = Intel8271Constants.FmBitsPerWord;
        _writeHalfDelay = _writeGateDelayCycles;
        _writeFraction = 0;
    }

    private void FormatEndIndex()
    {
        // Le formatage ne coupe pas un secteur long au deuxième index ; seul GAP4 attend l’index final.
        if (_command != Intel8271Constants.Format || _writePhase != WritePhase.Gap4) return;
        _writeFinishRequested = _writeFinishingFormat = true;
        if (_writeData) _writeStopping = true;
    }
}
