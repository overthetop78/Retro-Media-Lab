using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void EmitStep()
    {
        if (!_direction && _trackZero)
        {
            _track = 0;
            Positioned();
            return;
        }
        _step = true;
        StepPulses++;
        _restoreSteps++;
        if ((_command & Wd177xConstants.CommandMask) is Wd177xConstants.RestoreCommand or Wd177xConstants.SeekCommand || (_command & Wd177xConstants.UpdateTrackFlag) != 0)
            _track = unchecked((byte)(_track + (_direction ? 1 : -1)));
        _phase = Phase.StepPulse;
        _timer = DoubleDensity ? Wd177xConstants.MfmStepPulseClocks : Wd177xConstants.FmStepPulseClocks;
        PublishDriveSignals();
    }

    private void AfterStepDelay()
    {
        var kind = _command & Wd177xConstants.CommandMask;
        if (kind == Wd177xConstants.RestoreCommand)
        {
            if (_trackZero) { _track = 0; Positioned(); return; }
            if (_restoreSteps >= Wd177xConstants.MaximumRestoreSteps)
            {
                Complete((_command & Wd177xConstants.VerifyFlag) != 0 ? Wd177xConstants.NotFound : (byte)0);
                return;
            }
        }
        else if (kind != Wd177xConstants.SeekCommand || _track == _seekTarget) { Positioned(); return; }
        EmitStep();
    }

    private void Positioned()
    {
        if ((_command & Wd177xConstants.VerifyFlag) == 0) { Complete(); return; }
        _verify = true;
        _phase = Phase.Settle;
        _timer = Milliseconds(_model == Wd177xModel.Wd1772
            ? Wd177xConstants.Wd1772SettleMilliseconds : Wd177xConstants.Wd1770SettleMilliseconds);
    }
}
