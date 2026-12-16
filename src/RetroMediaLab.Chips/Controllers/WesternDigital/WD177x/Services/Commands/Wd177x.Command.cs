using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void Command(byte value)
    {
        if (_reset) return;
        if ((value & C.CommandMask) == C.ForceInterruptCommand)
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
            _forceIndex = (value & C.InterruptOnIndex) != 0;
            if ((value & C.ForceConditionMask) == 0) _forceImmediate = false;
            else if ((value & C.InterruptImmediate) != 0) _forceImmediate = true;
            SetInterrupts(_forceImmediate, false);
            PublishDriveSignals();
            return;
        }
        if (Active) return;
        _command = value;
        _typeOne = value < C.FirstDataCommand;
        _errors = 0;
        SetInterrupts(_forceImmediate, false);
        _forceIndex = _verify = false;
        _timer = 0;
        _idleIndexes = _searchIndexes = 0;
        _reader.Reset();
        _writer.Reset();
        _writer.PrecompensationEnabled = (value & C.DisablePrecompensation) == 0;
        if (!_motor)
        {
            _motor = true;
            _spinComplete = false;
            _motorIndexes = 0;
            if ((value & C.DisableSpinUp) == 0)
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
            var kind = _command & C.CommandMask;
            _seekTarget = _data;
            _restoreSteps = 0;
            if (kind == C.RestoreCommand)
            {
                _track = byte.MaxValue;
                _data = 0;
                _seekTarget = 0;
                _direction = false;
            }
            else if (kind == C.SeekCommand) _direction = _seekTarget > _track;
            else if ((_command & C.CommandGroupMask) == C.StepInCommand) _direction = true;
            else if ((_command & C.CommandGroupMask) == C.StepOutCommand) _direction = false;
            if (kind == C.RestoreCommand && _trackZero || kind == C.SeekCommand && _track == _seekTarget)
            {
                if (kind == C.RestoreCommand) _track = 0;
                Positioned();
                return;
            }
            _phase = Phase.DirectionSetup;
            _timer = (DoubleDensity ? C.MfmDirectionClocks : C.FmDirectionClocks);
            return;
        }
        if ((_command & C.SettleFlag) != 0)
        {
            _phase = Phase.Settle;
            _timer = Milliseconds(_model == Wd177xModel.Wd1772 ? C.Wd1772SettleMilliseconds : C.Wd1770SettleMilliseconds);
        }
        else BeginDataCommand();
    }
}
