using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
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
            PublishDriveControl((byte)(_driveOutput & ~C.OutputStep));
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
            var first = _drive == 0 ? C.BadTrack00 : C.BadTrack10;
            for (var bad = 0; bad < C.BadTracksPerDrive; bad++)
                if (_special[first + bad] <= _seekTarget) _seekTarget = (_seekTarget + 1) & byte.MaxValue;
        }
        _seekDirection = _recalibrating || _seekTarget < _tracks[_drive] ? -1 : 1;
        _seekRemaining = _recalibrating ? C.MaximumRecalibrateSteps : Math.Abs(_seekTarget - _tracks[_drive]);
        _didStep = false;
        PublishDriveControl((byte)((_driveOutput & ~(C.OutputDirection | C.OutputLowCurrent | C.OutputStep)) |
            (_seekDirection > 0 ? C.OutputDirection : 0) | (_seekTarget >= C.LowCurrentTrack ? C.OutputLowCurrent : 0)));
        _tracks[_drive] = (byte)_seekTarget;
        if ((_mode & C.SingleActuator) != 0) _tracks[0] = _tracks[1] = (byte)_seekTarget;
        if (SeekFinished()) { FinishSeek(); return; }
        SetPhase(Phase.SeekSetup);
        _delay = MechanicalDelay(checked(_clock * C.DirectionSetupMicroseconds / C.MicrosecondsPerSecond));
    }

    private bool SeekFinished() => _seekRemaining == 0 || _recalibrating && TrackZero();
}
