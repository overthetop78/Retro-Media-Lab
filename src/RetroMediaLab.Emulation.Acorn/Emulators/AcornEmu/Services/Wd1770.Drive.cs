using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using System.IO;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;
using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

/// <summary>Câblage des lecteurs aux broches WD1770/1772. Les médias restent empruntés à la machine.</summary>
internal sealed partial class Wd1770Drive
{
    private static readonly IReadOnlyDictionary<string, int> FmAttributes = new Dictionary<string, int>
        { [Wd1770DriveConstants.FmPhysicalLayout] = Wd1770DriveConstants.PhysicalLayoutEnabled };
    private static readonly IReadOnlyDictionary<string, int> MfmAttributes = new Dictionary<string, int>
        { [Wd1770DriveConstants.MfmPhysicalLayout] = Wd1770DriveConstants.PhysicalLayoutEnabled };
    private readonly Func<int, IEmulationDiskImage?> _images;
    private readonly int _ownerClock;
    private readonly uint _siliconClock;
    private readonly int _clocksPerOwnerTick;
    private readonly int _ownerClockRemainder;
    private readonly uint _nanosecondsPerClock;
    private readonly uint _nanosecondRemainder;
    private readonly int[] _tracks;
    private readonly uint[] _rotation;
    private readonly ulong[] _revolutionNumbers;
    private readonly uint[] _revolutionPeriods;
    private int _cachedDrive = -1;
    private uint[] _cachedRevolutionPeriods = [];
    private uint[][] _cachedRevolutionPulses = [];
    private uint _writePeriod = Wd1770DriveConstants.RevolutionNanoseconds;
    private readonly long[] _seeks;
    private readonly long[] _reads;
    private readonly long[] _writes;
    private long _ownerFraction;
    private ulong _time;
    private ulong _nanosecondFraction;
    private ulong _tickBaseHalfClock;
    private ulong _readUntil;
    private bool _carryPulse;
    private bool _indexPin;
    private bool _readDataPin;
    private int _drive;
    private int _side;
    private bool _selected = true;
    private bool? _motorOverride;
    private bool _changed = true;
    private bool _previousStep;
    private bool _previousGate;
    private bool _previousMotor;
    private bool _previousReading;
    private bool _previousWriting;
    private int _previousDrive;
    private int _previousSide;
    private bool _previousDensity;
    private long _lastReads;
    private long _lastWrites;
    private IEmulationDiskImage? _cachedImage;
    private int _cachedTrack = -1;
    private int _cachedSide = -1;
    private bool _cachedDensity;
    private uint[] _pulses = [];
    private int _nextPulse;
    private IEmulationDiskImage? _writingImage;
    private int _writingDrive;
    private int _writingTrack;
    private int _writingSide;
    private bool _writingDensity;
    private ulong _writeStarted;
    private uint _writePhase;
    private readonly List<uint> _writtenPulses = [];

    internal Wd177x Chip { get; }
    internal int Drive
    {
        get => _drive;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value, _tracks.Length);
            if (_drive == value) return;
            Synchronize();
            _drive = value;
            _changed = true;
        }
    }
    internal int Side { get => _side; set { if (_side != value) { _side = value; _changed = true; } } }
    internal bool Selected { get => _selected; set { if (_selected != value) { _selected = value; _changed = true; } } }
    internal bool? MotorOverride { get => _motorOverride; set { if (_motorOverride != value) { _motorOverride = value; _changed = true; } } }
    internal bool DoubleDensity
    {
        get => Chip.DoubleDensity;
        set { if (Chip.DoubleDensity != value) { Chip.DoubleDensity = value; _changed = true; } }
    }
    internal int MechanicalSpeedPercent { get; set; } = Wd1770DriveConstants.NormalSpeedPercent;
    internal bool Active => Chip.Active;
    internal bool Reading => Chip.Reading;
    internal bool Writing => Chip.Writing;
    internal bool Motor => Chip.Motor;
    internal bool Drq => Chip.Drq;
    internal bool Irq => Chip.Irq;
    internal bool Nmi => Chip.Nmi;
    internal long SeekSteps(int drive) => _seeks[drive];
    internal long ReadBytes(int drive) => _reads[drive];
    internal long WrittenBytes(int drive) => _writes[drive];
    private bool DriveMotor => Selected && (MotorOverride ?? Chip.Motor);
    private string EncodingId => DoubleDensity ? Wd1770DriveConstants.MfmEncoding : Wd1770DriveConstants.FmEncoding;
    private uint CellNanoseconds => DoubleDensity ? Wd1770DriveConstants.MfmCellNanoseconds : Wd1770DriveConstants.FmCellNanoseconds;
    private IReadOnlyDictionary<string, int> Attributes => DoubleDensity ? MfmAttributes : FmAttributes;

    internal Wd1770Drive(Func<int, IEmulationDiskImage?> images, int ticksPerSecond = Wd1770DriveConstants.OwnerClock,
        Wd177xModel model = Wd177xModel.Wd1770, int driveCount = Wd1770DriveConstants.DefaultDriveCount)
    {
        ArgumentNullException.ThrowIfNull(images);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        ArgumentOutOfRangeException.ThrowIfLessThan(driveCount, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(driveCount, Wd1770DriveConstants.MaximumDriveCount);
        _images = images;
        _ownerClock = ticksPerSecond;
        Chip = new(model);
        _siliconClock = (uint)Chip.ClockFrequency;
        _clocksPerOwnerTick = Chip.ClockFrequency / _ownerClock;
        _ownerClockRemainder = Chip.ClockFrequency % _ownerClock;
        _nanosecondsPerClock = Wd1770DriveConstants.NanosecondsPerSecond / (uint)Chip.ClockFrequency;
        _nanosecondRemainder = Wd1770DriveConstants.NanosecondsPerSecond % (uint)Chip.ClockFrequency;
        Chip.DriveSignalsChanged += () => _changed = true;
        Chip.WriteDataChanged += CaptureWriteData;
        _tracks = new int[driveCount];
        _rotation = new uint[driveCount];
        _revolutionNumbers = new ulong[driveCount];
        _revolutionPeriods = new uint[driveCount];
        Array.Fill(_revolutionPeriods, Wd1770DriveConstants.RevolutionNanoseconds);
        _seeks = new long[driveCount];
        _reads = new long[driveCount];
        _writes = new long[driveCount];
        Synchronize();
    }

    internal byte Read(int register)
    {
        Synchronize();
        var value = Chip.Read(register);
        CaptureCounts();
        return value;
    }
    internal void Write(int register, byte value)
    {
        Synchronize();
        Chip.Write(register, value);
        CaptureCounts();
        Synchronize();
    }
    internal void Reset() { Chip.Reset(); _changed = true; Synchronize(); }
    internal void SetReset(bool active) { Chip.SetReset(active); _changed = true; Synchronize(); }
    internal void MediaChanged(int drive)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(drive);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(
            drive,
            _tracks.Length);

        if (_writingImage is not null
            && _writingDrive == drive)
        {
            PublishWindow(false);
        }

        _revolutionNumbers[drive] = 0;

        if (_cachedDrive == drive || _drive == drive)
        {
            InvalidateTrack();
        }

        _changed = true;

        Synchronize();
    }
}
