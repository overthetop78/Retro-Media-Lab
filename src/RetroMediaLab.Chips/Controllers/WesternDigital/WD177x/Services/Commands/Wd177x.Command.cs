using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void Command(byte value)
    {
        if (_reset) return;
        if ((value & Wd177xConstants.CommandMask) == Wd177xConstants.ForceInterruptCommand)
        {
            var wasActive = Active;
            _phase = Phase.Idle;
            _timer = 0;
            _writer.SetGate(false);
            _step = false;
            if (!wasActive)
            {
                _typeOne = true;
                _errors = 0;
                if (_model == Wd177xModel.Wd1772) _motor = true;
            }
            _idleIndexes = 0;
            _forceIndex = (value & Wd177xConstants.InterruptOnIndex) != 0;
            if ((value & Wd177xConstants.ForceConditionMask) == 0) _forceImmediate = false;
            else if ((value & Wd177xConstants.InterruptImmediate) != 0) _forceImmediate = true;
            SetInterrupts(_forceImmediate, false);
            PublishDriveSignals();
            return;
        }
        if (Active) return;
        _command = value;
        _typeOne = value < Wd177xConstants.FirstDataCommand;
        _errors = 0;
        SetInterrupts(_forceImmediate, false);
        _forceIndex = _verify = false;
        _timer = 0;
        _idleIndexes = _searchIndexes = 0;
        _reader.Reset();
        _writer.Reset();
        _writer.PrecompensationEnabled = (value & Wd177xConstants.DisablePrecompensation) == 0;
        if (!_motor)
        {
            _motor = true;
            _spinComplete = false;
            _motorIndexes = 0;
            if ((value & Wd177xConstants.DisableSpinUp) == 0)
            {
                _spinIndexes = 0;
                _phase = Phase.SpinUp;
                PublishDriveSignals();
                return;
            }
        }
        Dispatch();
    }

    private void Dispatch()
    {
        DispatchCommand();
        PublishDriveSignals();
    }

    private void DispatchCommand()
    {
        if (_typeOne)
        {
            var kind = _command & Wd177xConstants.CommandMask;
            _seekTarget = _data;
            _restoreSteps = 0;
            if (kind == Wd177xConstants.RestoreCommand)
            {
                _track = byte.MaxValue;
                _data = 0;
                _seekTarget = 0;
                _direction = false;
            }
            else if (kind == Wd177xConstants.SeekCommand) _direction = _seekTarget > _track;
            else if ((_command & Wd177xConstants.CommandGroupMask) == Wd177xConstants.StepInCommand) _direction = true;
            else if ((_command & Wd177xConstants.CommandGroupMask) == Wd177xConstants.StepOutCommand) _direction = false;
            if (kind == Wd177xConstants.RestoreCommand && _trackZero || kind == Wd177xConstants.SeekCommand && _track == _seekTarget)
            {
                if (kind == Wd177xConstants.RestoreCommand) _track = 0;
                Positioned();
                return;
            }
            _phase = Phase.DirectionSetup;
            _timer = (DoubleDensity ? Wd177xConstants.MfmDirectionClocks : Wd177xConstants.FmDirectionClocks);
            return;
        }
        if ((_command & Wd177xConstants.SettleFlag) != 0)
        {
            _phase = Phase.Settle;
            _timer = Milliseconds(_model == Wd177xModel.Wd1772 ? Wd177xConstants.Wd1772SettleMilliseconds : Wd177xConstants.Wd1770SettleMilliseconds);
        }
        else BeginDataCommand();
    }
}
