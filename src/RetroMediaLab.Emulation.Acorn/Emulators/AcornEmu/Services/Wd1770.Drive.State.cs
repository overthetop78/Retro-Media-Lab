using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class Wd1770Drive
{
    internal Wd1770DriveState CaptureState() => new()
    {
        RevolutionNumbers =
            (ulong[])_revolutionNumbers.Clone(),

        RevolutionPeriods =
            (uint[])_revolutionPeriods.Clone(),

        CachedDrive = _cachedDrive,

        CachedRevolutionPeriods = _cachedTrack >= 0 && _cachedRevolutionPeriods.Length == 0
            ? null
            : (uint[])_cachedRevolutionPeriods.Clone(),

        CachedRevolutionPulses = _cachedTrack >= 0 && _cachedRevolutionPeriods.Length == 0
            ? null
            : _cachedRevolutionPulses
                .Select(pulses => (uint[])pulses.Clone())
                .ToArray(),

        WritePeriod = _writePeriod,
        OwnerClock = _ownerClock,
        Chip = Chip.CaptureState(),
        CachedImageDrive = FindStateImage(_cachedImage),
        WritingImageDrive = FindStateImage(_writingImage),
        Pulses = (uint[])_pulses.Clone(),
        WrittenPulses = _writtenPulses.ToArray(),
        MechanicalSpeedPercent = MechanicalSpeedPercent,
        Tracks = (int[])_tracks.Clone(),
        Rotation = (uint[])_rotation.Clone(),
        Seeks = (long[])_seeks.Clone(),
        Reads = (long[])_reads.Clone(),
        Writes = (long[])_writes.Clone(),
        OwnerFraction = _ownerFraction,
        Time = _time,
        NanosecondFraction = _nanosecondFraction,
        TickBaseHalfClock = _tickBaseHalfClock,
        ReadUntil = _readUntil,
        CarryPulse = _carryPulse,
        IndexPin = _indexPin,
        ReadDataPin = _readDataPin,
        Drive = _drive,
        Side = _side,
        Selected = _selected,
        MotorOverride = _motorOverride,
        Changed = _changed,
        PreviousStep = _previousStep,
        PreviousGate = _previousGate,
        PreviousMotor = _previousMotor,
        PreviousReading = _previousReading,
        PreviousWriting = _previousWriting,
        PreviousDrive = _previousDrive,
        PreviousSide = _previousSide,
        PreviousDensity = _previousDensity,
        LastReads = _lastReads,
        LastWrites = _lastWrites,
        CachedTrack = _cachedTrack,
        CachedSide = _cachedSide,
        CachedDensity = _cachedDensity,
        NextPulse = _nextPulse,
        WritingDrive = _writingDrive,
        WritingTrack = _writingTrack,
        WritingSide = _writingSide,
        WritingDensity = _writingDensity,
        WriteStarted = _writeStarted,
        WritePhase = _writePhase,
    };

    private void ValidateRotationState(Wd1770DriveState state)
    {
        var driveCount = _tracks.Length;

        if ((uint)state.Drive >= driveCount
            || (uint)state.PreviousDrive >= driveCount
            || (uint)state.WritingDrive >= driveCount
            || state.CachedDrive < -1
            || state.CachedDrive >= driveCount
            || state.NextPulse < 0
            || state.NextPulse > state.Pulses.Length
            || state.OwnerFraction < 0
            || state.OwnerFraction >= _ownerClock
            || state.NanosecondFraction >= _siliconClock)
        {
            throw new ArgumentException(null, nameof(state));
        }

        if ((state.RevolutionNumbers is null)
            != (state.RevolutionPeriods is null))
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (state.RevolutionNumbers is { } numbers
            && numbers.Length != driveCount)
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (state.RevolutionPeriods is { } periods
            && periods.Length != driveCount)
        {
            throw new ArgumentException(null, nameof(state));
        }

        for (var drive = 0; drive < driveCount; drive++)
        {
            var period = state.RevolutionPeriods is { } values
                ? values[drive]
                : Wd1770DriveConstants.RevolutionNanoseconds;

            if (period == 0
                || state.Rotation[drive] >= period
                || state.Tracks[drive] < 0
                || state.Tracks[drive] > byte.MaxValue)
            {
                throw new ArgumentException(null, nameof(state));
            }
        }

        var cachedPeriods = state.CachedRevolutionPeriods;
        var cachedPulses = state.CachedRevolutionPulses;

        if ((cachedPeriods is null) != (cachedPulses is null))
        {
            throw new ArgumentException(null, nameof(state));
        }

        if (cachedPeriods is not null
            && cachedPulses is not null)
        {
            if (cachedPeriods.Length != cachedPulses.Length)
            {
                throw new ArgumentException(null, nameof(state));
            }

            for (var revolution = 0;
                revolution < cachedPeriods.Length;
                revolution++)
            {
                var period = cachedPeriods[revolution];
                var pulses = cachedPulses[revolution];

                if (period == 0 || pulses is null)
                {
                    throw new ArgumentException(null, nameof(state));
                }

                uint previous = 0;

                foreach (var pulse in pulses)
                {
                    if (pulse <= previous || pulse > period)
                    {
                        throw new ArgumentException(null, nameof(state));
                    }

                    previous = pulse;
                }
            }

            if (state.CachedTrack >= 0)
            {
                if (state.CachedDrive < 0
                    || cachedPeriods.Length == 0
                    || state.RevolutionNumbers is null
                    || state.RevolutionPeriods is null)
                {
                    throw new ArgumentException(null, nameof(state));
                }

                var index = (int)(
                    state.RevolutionNumbers[state.CachedDrive]
                    % (ulong)cachedPeriods.Length);

                if (cachedPeriods[index]
                        != state.RevolutionPeriods[state.CachedDrive]
                    || !state.Pulses.AsSpan()
                        .SequenceEqual(cachedPulses[index]))
                {
                    throw new ArgumentException(null, nameof(state));
                }
            }
            else if (cachedPeriods.Length != 0)
            {
                throw new ArgumentException(null, nameof(state));
            }
        }

        if (state.WritingImageDrive is not null)
        {
            var period = state.WritePeriod == 0
                ? Wd1770DriveConstants.RevolutionNanoseconds
                : state.WritePeriod;

            if (!state.Chip.Writer.Gate
                || state.WritePhase >= period
                || state.WriteStarted > state.Time
                || state.WritingImageDrive != state.WritingDrive)
            {
                throw new ArgumentException(null, nameof(state));
            }

            var duration = state.Time - state.WriteStarted;

            if (duration > period)
            {
                throw new ArgumentException(null, nameof(state));
            }

            uint previous = 0;

            for (var index = 0;
                index < state.WrittenPulses.Length;
                index++)
            {
                var pulse = state.WrittenPulses[index];

                if (pulse > duration
                    || (index > 0 && pulse <= previous))
                {
                    throw new ArgumentException(null, nameof(state));
                }

                previous = pulse;
            }
        }
        else if (state.WrittenPulses.Length != 0)
        {
            throw new ArgumentException(null, nameof(state));
        }
    }

    internal bool CanRestoreState(Wd1770DriveState state)
    {
        try { ValidateContextState(state); return true; }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { return false; }
    }

    private void ValidateContextState(Wd1770DriveState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.OwnerClock != _ownerClock || state.Pulses is null || state.WrittenPulses is null
            || state.Tracks?.Length != _tracks.Length
            || state.Rotation?.Length != _rotation.Length
            || state.Seeks?.Length != _seeks.Length
            || state.Reads?.Length != _reads.Length
            || state.Writes?.Length != _writes.Length
            ) throw new ArgumentException(nameof(state));
        ValidateRotationState(state);
        _ = ResolveStateImage(state.CachedImageDrive);
        _ = ResolveStateImage(state.WritingImageDrive);
        if (!Chip.CanRestoreState(state.Chip)) throw new ArgumentException(null, nameof(state));
    }

    internal void RestoreState(Wd1770DriveState state)
    {
        ValidateContextState(state);
        var cached = ResolveStateImage(state.CachedImageDrive);
        var writing = ResolveStateImage(state.WritingImageDrive);
        Chip.RestoreState(state.Chip);
        _cachedImage = cached;
        _writingImage = writing;
        _pulses = (uint[])state.Pulses.Clone();
        _writtenPulses.Clear();
        _writtenPulses.AddRange(state.WrittenPulses);
        MechanicalSpeedPercent = state.MechanicalSpeedPercent;
        state.Tracks.CopyTo(_tracks, 0);
        state.Rotation.CopyTo(_rotation, 0);
        state.Seeks.CopyTo(_seeks, 0);
        state.Reads.CopyTo(_reads, 0);
        state.Writes.CopyTo(_writes, 0);
        _ownerFraction = state.OwnerFraction;
        _time = state.Time;
        _nanosecondFraction = state.NanosecondFraction;
        _tickBaseHalfClock = state.TickBaseHalfClock;
        _readUntil = state.ReadUntil;
        _carryPulse = state.CarryPulse;
        _indexPin = state.IndexPin;
        _readDataPin = state.ReadDataPin;
        _drive = state.Drive;
        _side = state.Side;
        _selected = state.Selected;
        _motorOverride = state.MotorOverride;
        _changed = state.Changed;
        _previousStep = state.PreviousStep;
        _previousGate = state.PreviousGate;
        _previousMotor = state.PreviousMotor;
        _previousReading = state.PreviousReading;
        _previousWriting = state.PreviousWriting;
        _previousDrive = state.PreviousDrive;
        _previousSide = state.PreviousSide;
        _previousDensity = state.PreviousDensity;
        _lastReads = state.LastReads;
        _lastWrites = state.LastWrites;
        _cachedTrack = state.CachedTrack;
        _cachedSide = state.CachedSide;
        _cachedDensity = state.CachedDensity;
        _nextPulse = state.NextPulse;
        _writingDrive = state.WritingDrive;
        _writingTrack = state.WritingTrack;
        _writingSide = state.WritingSide;
        _writingDensity = state.WritingDensity;
        _writeStarted = state.WriteStarted;
        _writePhase = state.WritePhase;
        if (state.RevolutionNumbers is { } numbers)
        {
            numbers.CopyTo(_revolutionNumbers, 0);
        }
        else
        {
            Array.Clear(_revolutionNumbers);
        }

        if (state.RevolutionPeriods is { } periods)
        {
            periods.CopyTo(_revolutionPeriods, 0);
        }
        else
        {
            Array.Fill(
                _revolutionPeriods,
                Wd1770DriveConstants.RevolutionNanoseconds);
        }

        _cachedDrive = state.CachedDrive >= 0
            ? state.CachedDrive
            : state.CachedTrack >= 0
                ? state.PreviousDrive
                : -1;

        _cachedRevolutionPeriods =
            state.CachedRevolutionPeriods is { } cachedPeriods
                ? (uint[])cachedPeriods.Clone()
                : [];

        _cachedRevolutionPulses =
            state.CachedRevolutionPulses is { } cachedPulses
                ? cachedPulses
                    .Select(pulses => (uint[])pulses.Clone())
                    .ToArray()
                : [];

        _writePeriod = state.WritePeriod != 0
            ? state.WritePeriod
            : Wd1770DriveConstants.RevolutionNanoseconds;
    }

    private int? FindStateImage(IEmulationDiskImage? image)
    {
        if (image is null) return null;
        for (var drive = 0; drive < _tracks.Length; drive++)
            if (ReferenceEquals(_images(drive), image)) return drive;
        throw new InvalidOperationException();
    }

    private IEmulationDiskImage? ResolveStateImage(int? drive)
    {
        if (drive is null) return null;
        if ((uint)drive.Value >= _tracks.Length) throw new ArgumentException(nameof(drive));
        return _images(drive.Value) ?? throw new InvalidOperationException();
    }
}
