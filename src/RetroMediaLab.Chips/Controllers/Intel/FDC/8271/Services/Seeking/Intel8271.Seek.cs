using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private bool _externalCount;
    private bool _recalibrating;
    private bool _didStep;
    private int _seekRemaining;
    private int _seekTarget;
    private int _seekDirection;

    /// <summary>Un front Count fait avancer le positionnement lorsque Step Rate vaut zéro.</summary>
    public void SetCount(bool asserted)
    {
        var rising = asserted && !_externalCount;
        _externalCount = asserted;
        if (!rising || _phase != Phase.ExternalSeek || _resetAsserted) return;
        StepDrive();
        if (SeekFinished())
        {
            PublishDriveControl((byte)(_driveOutput & ~Intel8271Constants.OutputStep));
            FinishSeek();
        }
        PublishClockEvent();
    }

    private void BeginPositioning()
    {
        _seekTarget = (_parameters[0] + _seekRetryCount) & byte.MaxValue;
        _recalibrating = _seekTarget == 0;
        if (!_recalibrating)
        {
            var first = _drive == 0 ? Intel8271Constants.BadTrack00 : Intel8271Constants.BadTrack10;
            for (var bad = 0; bad < Intel8271Constants.BadTracksPerDrive; bad++)
                if (_special[first + bad] <= _seekTarget) _seekTarget = (_seekTarget + 1) & byte.MaxValue;
        }
        _seekDirection = _recalibrating || _seekTarget < _tracks[_drive] ? -1 : 1;
        _seekRemaining = _recalibrating ? Intel8271Constants.MaximumRecalibrateSteps : Math.Abs(_seekTarget - _tracks[_drive]);
        _didStep = false;
        PublishDriveControl((byte)((_driveOutput & ~(Intel8271Constants.OutputDirection | Intel8271Constants.OutputLowCurrent | Intel8271Constants.OutputStep)) |
            (_seekDirection > 0 ? Intel8271Constants.OutputDirection : 0) | (_seekTarget >= Intel8271Constants.LowCurrentTrack ? Intel8271Constants.OutputLowCurrent : 0)));
        _tracks[_drive] = (byte)_seekTarget;
        if ((_mode & Intel8271Constants.SingleActuator) != 0) _tracks[0] = _tracks[1] = (byte)_seekTarget;
        if (SeekFinished()) { FinishSeek(); return; }
        SetPhase(Phase.SeekSetup);
        _delay = MechanicalDelay(_directionSetupTicks);
    }

    private bool SeekFinished() => _seekRemaining == 0 || _recalibrating && TrackZero();
}
