using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public void MediaChanged(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, _drives.Length);
        ObserveImageChange(unit);
    }

    private void ObserveImageChange() => ObserveImageChange(_unit);

    private void ObserveImageChange(int unit)
    {
        var drive = _drives[unit];
        var image = _disk(unit);
        if (ReferenceEquals(drive.Image, image)) return;
        var interrupted = unit == _unit && _phase is not (AtaPhase.Idle or AtaPhase.Reset);
        var head = drive.Head;
        ReplaceImage(drive, image, unit);
        ResetRegisters(drive);
        drive.Head = head;
        DefaultGeometry(drive);
        drive.Multiple = 0;
        drive.EightBit = false;
        drive.PreserveSettings = false;
        if (interrupted) Finish(C.AbortError);
        else
        {
            drive.Status = _phase == AtaPhase.Reset ? C.Busy : C.IdleStatus;
            UpdateInterrupt();
        }
    }

    private void ReplaceImage(Drive drive, IDiskSectors? image, int unit)
    {
        drive.Signals?.SetActivity(false, false);
        drive.Image = image;
        drive.Signals = image is null ? null : _driveSignals?.Invoke(unit);
    }
}
