using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private byte _writeLatch;
    private bool _writeLatchFull;

    private void BeginSectorWrite()
    {
        _serialPhase = SerialPhase.Writing;
        SetPhase(Phase.Write);
        PublishDriveControl((byte)(_driveOutput | Intel8271Constants.OutputWriteEnable));
        _writePhase = WritePhase.DataSync;
        _writeRun = Intel8271Constants.FmSyncBytes;
        _writeHalfBit = Intel8271Constants.FmBitsPerWord;
        _writeHalfDelay = _writeGateDelayCycles;
        _writePulseAge = -1;
        _writeFraction = 0;
    }

    private void CaptureSerialWrite(byte value)
    {
        if (_serialPhase != SerialPhase.Writing) return;
        _writeLatch = value;
        _writeLatchFull = true;
        _writtenBytes[_drive]++;
    }

    private bool RequestSerialWrite() => SerialRequest(0);

    private bool ConsumeSerialWrite(out byte value)
    {
        value = _writeLatch;
        if (_awaitingData || !_writeLatchFull) { Complete(Intel8271Constants.LateDma); return false; }
        _writeLatchFull = false;
        return true;
    }

    private void FinishSerialWrite()
    {
        _writeStopping = _writeFinishRequested = false;
        if (_writeFinishingFormat)
        {
            Complete(0);
            return;
        }
        PublishDriveControl((byte)(_driveOutput & ~Intel8271Constants.OutputWriteEnable));
        _writePhase = WritePhase.Inactive;
        _serialClockStarted = _clockPulse = _dataPulse = false;
        _serialFraction = 0;
        SerialNextSector();
    }
}
