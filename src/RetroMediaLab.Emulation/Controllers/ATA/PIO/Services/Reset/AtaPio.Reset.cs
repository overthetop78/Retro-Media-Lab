using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public void Reset()
    {
        _control = 0;
        _unit = 0;
        BeginReset(hardware: true);
    }

    private void BeginReset(bool hardware)
    {
        _phase = AtaPhase.Reset;
        _unit = 0;
        _remaining = _offset = _length = 0;
        for (var unit = 0; unit < _drives.Length; unit++)
        {
            var drive = _drives[unit];
            drive.Signals?.SetActivity(false, false);
            var image = _disk(unit);
            var signals = image is null ? null : _driveSignals?.Invoke(unit);
            if (!ReferenceEquals(drive.Signals, signals)) signals?.SetActivity(false, false);
            drive.Image = image;
            drive.Signals = signals;
            ResetRegisters(drive);
            DefaultGeometry(drive);
            if (hardware || !drive.PreserveSettings)
            {
                drive.Multiple = 0;
                drive.EightBit = drive.PreserveSettings = false;
            }
            drive.Status = C.Busy;
        }
        ScheduleDelay(Current.ReadLatency);
        UpdateInterrupt();
    }

    private static void ResetRegisters(Drive drive)
    {
        drive.Error = C.DiagnosticPassed;
        drive.Count = drive.Sector = 1;
        drive.CylinderLow = drive.CylinderHigh = drive.Head = drive.Features = 0;
        drive.Interrupt = false;
    }
}
