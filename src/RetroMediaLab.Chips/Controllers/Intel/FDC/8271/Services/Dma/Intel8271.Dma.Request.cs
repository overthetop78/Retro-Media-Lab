using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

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
        SetStatus((byte)(_status & ~(C.Interrupt | C.NonDma)));
        PublishClockEvent();
    }

    private bool SerialRequest(byte value)
    {
        if (_awaitingData)
        {
            Complete(C.LateDma);
            return false;
        }

        uint generation = _sequencerGeneration;

        _data = value;
        _awaitingData = true;
        _dataRequest = true;
        _serialRequestTicks = _transferDeadlineTicks;

        SetStatus((byte)(
            C.Busy |
            ((_mode & C.NonDmaMode) != 0
                ? C.Interrupt | C.NonDma
                : 0)));

        return generation == _sequencerGeneration &&
               _serialPhase != SerialPhase.Inactive;
    }
}
