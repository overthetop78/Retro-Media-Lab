using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private bool CanReadTransfer =>
        _awaitingData &&
        _serialPhase != SerialPhase.Writing &&
        _phase is Phase.Read or Phase.Id or Phase.Verify;

    private bool CanWriteTransfer =>
        _awaitingData &&
        (_serialPhase == SerialPhase.Writing ||
         _phase == Phase.Scan);

    private void AcknowledgeData()
    {
        if (!_awaitingData) return;
        _dataRequest = _awaitingData = false;
        SetStatus((byte)(_status & ~(Intel8271Constants.Interrupt | Intel8271Constants.NonDma)));
        PublishClockEvent();
    }

    private bool SerialRequest(byte value)
    {
        if (_awaitingData)
        {
            Complete(Intel8271Constants.LateDma);
            return false;
        }

        uint generation = _sequencerGeneration;

        _data = value;
        _awaitingData = true;
        _dataRequest = true;
        _serialRequestTicks = _transferDeadlineTicks;

        SetStatus((byte)(
            Intel8271Constants.Busy |
            ((_mode & Intel8271Constants.NonDmaMode) != 0
                ? Intel8271Constants.Interrupt | Intel8271Constants.NonDma
                : 0)));

        return generation == _sequencerGeneration &&
               _serialPhase != SerialPhase.Inactive;
    }
}
