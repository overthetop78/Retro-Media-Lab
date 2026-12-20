using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private byte _result;
    private byte _deletedResult;

    private void Complete(
        byte result, bool interrupt = true)
    {
        unchecked { _sequencerGeneration++; }

        BeginTransition();

        try
        {
            StopSerialRead();

            PublishDriveControl((byte)(
                _driveOutput &
                ~(Intel8271Constants.OutputWriteEnable | Intel8271Constants.OutputStep)));

            _result = result;

            _awaitingData = false;
            _dataRequest = false;

            _buffer = [];
            _delay = 0;

            SetPhase(Phase.Idle);

            _unloadCount =
                _special[Intel8271Constants.LoadUnload] >> 4;

            if (_unloadCount == 0 && Motor)
                UnloadHead();

            SetStatus((byte)(
                Intel8271Constants.ResultFull |
                (interrupt ? Intel8271Constants.Interrupt : 0)));
        }
        finally
        {
            EndTransition();
        }

        PublishClockEvent();
    }
}
