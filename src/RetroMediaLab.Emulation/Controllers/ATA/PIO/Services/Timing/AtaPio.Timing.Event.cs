using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void ExecuteEvent()
    {
        if (_phase == AtaPhase.Reset)
        {
            foreach (var drive in _drives) drive.Status = C.IdleStatus;
            _phase = AtaPhase.Idle;
            UpdateInterrupt();
            return;
        }
        if (_command != AtaCommand.Diagnostic && !ReferenceEquals(Current.Image, _disk(_unit)))
        {
            Current.Signals?.SetActivity(false, false);
            Current.Image = _disk(_unit);
            Current.Signals = Current.Image is null ? null : _driveSignals?.Invoke(_unit);
            Finish(C.AbortError);
            return;
        }
        switch (_phase)
        {
            case AtaPhase.Reading: PrepareRead(); return;
            case AtaPhase.Writing: PrepareWrite(); return;
            case AtaPhase.Verifying: VerifySector(); return;
            case AtaPhase.Committing: CommitSector(); return;
        }
        ExecuteCommand();
    }
}
