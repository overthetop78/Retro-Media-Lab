using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private bool _resetAsserted;

    public bool ResetAsserted => _resetAsserted;

    public void Reset()
    {
        ResetCore(false);
    }

    public void SetReset(bool asserted)
    {
        if (_resetAsserted == asserted)
            return;

        if (asserted)
        {
            ResetCore(true);
        }
        else
        {
            _resetAsserted = false;
            PublishClockEvent();
        }
    }

    private void ResetCore(bool asserted)
    {
        unchecked { _sequencerGeneration++; }

        BeginTransition();

        try
        {
            _resetAsserted = asserted;

            ResetSerialRead();

            _result = 0;
            _data = 0;
            _command = 0;

            _awaitingData = false;
            _dataRequest = false;

            ResetBus();

            _mode = C.ModeFixed;

            Array.Clear(_special);

            _special[C.Mode] = _mode;
            _special[C.StepRate] = C.DefaultStepRate;
            _special[C.SettleTime] = C.DefaultSettleTime;
            _special[C.LoadUnload] = C.DefaultLoadUnload;

            _special[C.BadTrack00] = byte.MaxValue;
            _special[C.BadTrack01] = byte.MaxValue;
            _special[C.BadTrack10] = byte.MaxValue;
            _special[C.BadTrack11] = byte.MaxValue;

            _parameterCount = 0;
            _requiredParameters = 0;
            _sector = 0;
            _remaining = 0;
            _sectorSize = 0;
            _offset = 0;
            _delay = 0;
            _unloadCount = 0;

            _seekRemaining = 0;
            _seekTarget = 0;
            _seekDirection = 0;
            _seekRetryCount = 0;
            _recalibrating = false;
            _didStep = false;

            _deletedResult = 0;
            _scanResult = 0;
            _scanFieldOffset = 0;
            _scanMatches = false;
            _scanEqual = false;

            Array.Clear(_notReadyLatched);
            Array.Clear(_tracks);
            Array.Clear(_parameters);

            _buffer = [];

            UpdateTiming();

            SetActiveDrive(0);
            SetPhase(Phase.Idle);
            PublishDriveControl(0);
            SetStatus(0);
        }
        finally
        {
            EndTransition();
        }

        PublishClockEvent();
    }
}
