using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio : RetroMediaLab.Emulation.Controllers.ATA.PIO.Interfaces.IAtaPio
{
    private readonly Func<int, IDiskSectors?> _disk;

    private readonly Func<int, IDriveSignals?>? _driveSignals;

    private readonly int _clock;

    private readonly Drive[] _drives = [new(), new()];

    private AtaPhase _phase;

    private AtaCommand _command;

    private byte _control;

    private int _unit;

    private int _remaining;

    private int _offset;

    private int _length;

    private int _committed;

    private long _delay;

    private byte _transferError;

    private bool _dataOnly;

    private bool _firstWrite;

    private bool _irq;

    private bool _addressWrapped;

    public AtaPio(Func<int, IDiskSectors?> disk, int ticksPerSecond = C.DefaultClockHz, Func<int, IDriveSignals?>? driveSignals = null)
    {
        ArgumentNullException.ThrowIfNull(disk);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        _disk = disk;
        _driveSignals = driveSignals;
        _clock = ticksPerSecond;
        Reset();
    }
}
