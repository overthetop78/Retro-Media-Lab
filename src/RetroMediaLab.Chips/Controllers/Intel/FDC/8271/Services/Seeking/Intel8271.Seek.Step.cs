using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void MovePhysicalTrack(int direction)
    {
        _physicalTracks[_drive] = Math.Clamp(_physicalTracks[_drive] + direction, 0, byte.MaxValue);
        _seekSteps[_drive]++;
        if ((_mode & C.SingleActuator) != 0) _physicalTracks[1 - _drive] = _physicalTracks[_drive];
    }

    private void StepDrive()
    {
        MovePhysicalTrack(_seekDirection);
        _seekRemaining--;
        _didStep = true;
    }

    private void RaiseStep()
    {
        PublishDriveControl((byte)(_driveOutput | C.OutputStep));
        StepDrive();
        SetPhase(Phase.StepHigh);
        _delay = MechanicalDelay(checked(_clock * C.StepPulseMicroseconds / C.MicrosecondsPerSecond));
    }
}
