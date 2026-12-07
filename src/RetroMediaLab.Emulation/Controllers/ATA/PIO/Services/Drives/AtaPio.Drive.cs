using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;
using S = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private Drive Current => _drives[_unit];

    public int Unit => _unit;

    private static int CheckedUnit(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, C.DriveCount);
        return unit;
    }

    public void Configure(int unit, int readLatency, int writeLatency, int speedPercent)
    {
        var drive = _drives[CheckedUnit(unit)];
        ArgumentOutOfRangeException.ThrowIfNegative(readLatency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(readLatency, S.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(writeLatency);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(writeLatency, S.MaximumLatencyMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(speedPercent);
        drive.ReadLatency = readLatency;
        drive.WriteLatency = writeLatency;
        drive.Speed = speedPercent;
    }
}
