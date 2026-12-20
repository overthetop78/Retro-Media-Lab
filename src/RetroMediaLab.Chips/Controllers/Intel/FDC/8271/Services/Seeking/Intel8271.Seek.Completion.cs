using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void FinishSeek()
    {
        if (_recalibrating && !TrackZero()) { Complete(Intel8271Constants.TrackZeroNotFound); return; }
        if (_recalibrating)
        {
            _physicalTracks[_drive] = 0;
            if ((_mode & Intel8271Constants.SingleActuator) != 0) _physicalTracks[1 - _drive] = 0;
        }
        var delay = !Motor ? _loadTicks : _didStep ? _settleTicks : 0;
        PublishDriveControl((byte)(_driveOutput | Intel8271Constants.OutputLoadHead));
        SetPhase(Phase.HeadLoad);
        _delay = delay == 0 ? 0 : MechanicalDelay(delay);
    }

    private bool AdvancePositioning()
    {
        switch (_phase)
        {
            case Phase.SeekSetup:
                if (_stepTicks == 0) { PublishDriveControl((byte)(_driveOutput | Intel8271Constants.OutputStep)); SetPhase(Phase.ExternalSeek); }
                else RaiseStep();
                return true;
            case Phase.StepHigh:
                PublishDriveControl((byte)(_driveOutput & ~Intel8271Constants.OutputStep));
                SetPhase(Phase.StepWait);
                _delay = Math.Max(1, MechanicalDelay(_stepTicks) - MechanicalDelay(_stepPulseTicks));
                return true;
            case Phase.StepWait:
                if (SeekFinished()) FinishSeek(); else RaiseStep();
                return true;
            case Phase.ExternalSeek:
                return true;
            case Phase.HeadLoad:
            case Phase.Positioning:
                Positioned();
                return true;
            default:
                return false;
        }
    }
}
