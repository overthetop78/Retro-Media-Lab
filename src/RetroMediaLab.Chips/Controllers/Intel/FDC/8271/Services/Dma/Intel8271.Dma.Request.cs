using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void AcknowledgeData()
    {
        if (!_awaitingData) return;
        _dataRequest = _awaitingData = false;
        SetStatus((byte)(_status & ~(C.Interrupt | C.NonDma)));
        PublishClockEvent();
    }

    private void SerialRequest(byte value)
    {
        if (_awaitingData) { Complete(C.LateDma); return; }
        _data = value;
        _awaitingData = _dataRequest = true;
        _serialRequestTicks = _transferDeadlineTicks;
        SetStatus((byte)(C.Busy | ((_mode & C.NonDmaMode) != 0 ? C.Interrupt | C.NonDma : 0)));
    }
}
