using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;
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
        if ((_command & C.CommandMask) is C.RestoreCommand or C.SeekCommand || (_command & C.UpdateTrackFlag) != 0)
            _track = unchecked((byte)(_track + (_direction ? 1 : -1)));
        _phase = Phase.StepPulse;
        _timer = DoubleDensity ? C.MfmStepPulseClocks : C.FmStepPulseClocks;
        PublishDriveSignals();
    }

    private void AfterStepDelay()
    {
        var kind = _command & C.CommandMask;
        if (kind == C.RestoreCommand)
        {
            if (_trackZero) { _track = 0; Positioned(); return; }
            if (_restoreSteps >= C.MaximumRestoreSteps)
            {
                Complete((_command & C.VerifyFlag) != 0 ? C.NotFound : (byte)0);
                return;
            }
        }
        else if (kind != C.SeekCommand || _track == _seekTarget) { Positioned(); return; }
        EmitStep();
    }

    private void Positioned()
    {
        if ((_command & C.VerifyFlag) == 0) { Complete(); return; }
        _verify = true;
        _phase = Phase.Settle;
        _timer = Milliseconds(_model == Wd177xModel.Wd1772
            ? C.Wd1772SettleMilliseconds : C.Wd1770SettleMilliseconds);
    }
}
