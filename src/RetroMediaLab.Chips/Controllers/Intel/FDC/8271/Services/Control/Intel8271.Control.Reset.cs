using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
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

            _mode = Intel8271Constants.ModeFixed;

            Array.Clear(_special);

            _special[Intel8271Constants.Mode] = _mode;
            _special[Intel8271Constants.StepRate] = Intel8271Constants.DefaultStepRate;
            _special[Intel8271Constants.SettleTime] = Intel8271Constants.DefaultSettleTime;
            _special[Intel8271Constants.LoadUnload] = Intel8271Constants.DefaultLoadUnload;

            _special[Intel8271Constants.BadTrack00] = byte.MaxValue;
            _special[Intel8271Constants.BadTrack01] = byte.MaxValue;
            _special[Intel8271Constants.BadTrack10] = byte.MaxValue;
            _special[Intel8271Constants.BadTrack11] = byte.MaxValue;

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
