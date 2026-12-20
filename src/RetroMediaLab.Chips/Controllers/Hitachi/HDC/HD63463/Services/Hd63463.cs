using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

/// <summary>Hitachi HD63463 : port 16 bits, bloc de paramètres et deux buffers de secteur.
/// Le propriétaire avance l'horloge ; les images restent empruntées et ne sont jamais fermées ici.</summary>
public sealed partial class Hd63463 : RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Interfaces.IHd63463
{
    public Hd63463(Func<int, IDiskSectors?> disk, int ticksPerSecond = Hd63463Constants.DefaultClockHz, Func<int, IDriveSignals?>? driveSignals = null)
    {
        ArgumentNullException.ThrowIfNull(disk);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        _disk = disk;
        _driveSignals = driveSignals;
        _clock = ticksPerSecond;
        Reset();
    }

    private readonly Func<int, IDiskSectors?> _disk;

    private readonly Func<int, IDriveSignals?>? _driveSignals;

    private readonly int _clock;

    private byte _status;

    private Command _command;

    private Phase _phase;

    private bool _initialized;

    public bool Busy => (_status & Hd63463Constants.Busy) != 0;

    public byte Status => _status;
}
