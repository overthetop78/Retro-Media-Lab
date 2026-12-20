using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;
using System.IO;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Interfaces;
using Intel8271DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Intel8271DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

/// <summary>Câblage des lecteurs du module sur les broches du 8271 ; le SDK reste propriétaire de l'image.</summary>
internal sealed partial class Intel8271Drive
{
    private static readonly IReadOnlyDictionary<string, int> TrackAttributes =
        new Dictionary<string, int> { [Intel8271DriveConstants.PhysicalLayoutAttribute] = Intel8271DriveConstants.PhysicalLayoutEnabled };
    private readonly IIntel8271 _chip;
    private readonly Func<int, IEmulationDiskImage?> _images;
    private readonly Func<byte, int> _headSelect;
    private readonly int _ownerClock;
    private readonly uint _nanosecondsPerTick;
    private readonly int _nanosecondRemainder;
    private readonly uint _cellNanoseconds;
    private readonly uint _dataWindowThresholdNanoseconds;
    private long _timeFraction;
    private readonly int[] _tracks = new int[Intel8271.DriveCount];
    private readonly uint[] _rotation = new uint[Intel8271.DriveCount];
    private byte _previousControl;
    private bool _signalsChanged = true;
    private bool _trackChanged = true;
    private long _ownerTick;
    private long _nextControllerTick;
    private bool _readDataHigh;
    private readonly bool?[] _indexLevels = new bool?[Intel8271.DriveCount];
    private int _previousDrive;
    private bool _motor;
    private ulong _time;
    private ulong _lastReadPulse;
    private bool _hasReadPulse;
    private IEmulationDiskImage? _cachedImage;
    private int _cachedTrack = -1;
    private int _cachedHead = -1;
    private uint[] _pulses = [];
    private int _nextPulse;
    private IEmulationDiskImage? _writingImage;
    private int _writingTrack;
    private int _writingHead;
    private int _writingDrive;
    private ulong _writeStarted;
    private uint _writePhase;
    private readonly List<uint> _writtenPulses = [];

    internal Intel8271Drive(IIntel8271 chip, Func<int, IEmulationDiskImage?> images,
        int ownerClock = Intel8271.DefaultInputClock, int chipClock = Intel8271.DefaultControllerClock, Func<byte, int>? headSelect = null)
    {
        ArgumentNullException.ThrowIfNull(chip);
        ArgumentNullException.ThrowIfNull(images);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ownerClock);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chipClock);
        _chip = chip;
        _ownerTick = chip.InputClockCount;
        _nextControllerTick = chip.NextClockEvent ?? long.MaxValue;
        _chip.NextClockEventChanged += next =>
        {
            _nextControllerTick = next ?? long.MaxValue;
            PublishClockEvent();
        };
        _images = images;
        _ownerClock = ownerClock;
        _nanosecondsPerTick = checked((uint)(Intel8271DriveConstants.NanosecondsPerSecond / ownerClock));
        _nanosecondRemainder = checked((int)(Intel8271DriveConstants.NanosecondsPerSecond % ownerClock));
        _headSelect = headSelect ?? (static _ => 0);
        _cellNanoseconds = checked((uint)((long)Intel8271.ClocksPerHalfBit * Intel8271DriveConstants.NanosecondsPerSecond / chipClock));
        _dataWindowThresholdNanoseconds = checked((uint)((long)Intel8271DriveConstants.StandardSingleShotWindowNanoseconds
            * Intel8271DriveConstants.ReferenceControllerClock / chipClock));
        _chip.WriteDataChanged += WriteDataChanged;
        _chip.DriveSignalsChanged += () =>
        {
            _signalsChanged = true;
            _trackChanged = true;
            PublishClockEvent();
        };
    }

    internal void Tick()
    {
        // Les utilisateurs unitaires sans écouteur gardent le même parcours direct.
        if (_clockEventChanged is null)
        {
            TickCore();
            // Le chargement de piste a pu rétablir un écouteur pendant ce Tick.
            PublishClockEvent();
            return;
        }
        _clockMutationDepth++;
        try { TickCore(); }
        finally { _clockMutationDepth--; PublishClockEvent(); }
    }

    private void TickCore()
    {
        var elapsed = _nanosecondsPerTick;
        _timeFraction += _nanosecondRemainder;
        if (_timeFraction >= _ownerClock)
        {
            _timeFraction -= _ownerClock;
            elapsed++;
        }
        _time += elapsed;
        SynchronizeCore();
        if (_readDataHigh)
        {
            SynchronizeClock();
            _readDataHigh = false;
            _chip.SetUnseparatedData(false);
        }
        if (_motor)
        {
            var drive = _previousDrive;
            if (_writingImage is null && _trackChanged) EnsureTrack(drive);
            _rotation[drive] += elapsed;
            if (_rotation[drive] >= Intel8271DriveConstants.RevolutionNanoseconds)
            {
                if (_writingImage is null && _pulses.Length != 0 && _pulses[^1] == Intel8271DriveConstants.RevolutionNanoseconds)
                    ReadPulse();
                _rotation[drive] -= Intel8271DriveConstants.RevolutionNanoseconds;
                _nextPulse = 0;
            }
            SetIndexInput(drive, _rotation[drive] < Intel8271DriveConstants.IndexNanoseconds);
            while (_writingImage is null && _nextPulse < _pulses.Length && _pulses[_nextPulse] <= _rotation[drive])
            {
                ReadPulse();
                _nextPulse++;
            }
        }
        ++_ownerTick;
        if (_ownerTick >= _nextControllerTick) SynchronizeClock();
        SynchronizeCore();
    }

    internal void SynchronizeClock()
    {
        _chip.AdvanceTo(_ownerTick);
    }

    private void SetIndexInput(int drive, bool level)
    {
        if (_indexLevels[drive] == level) return;
        SynchronizeClock();
        _indexLevels[drive] = level;
        _chip.SetIndex(drive, level);
    }

    internal void Synchronize()
    {
        _clockMutationDepth++;
        try { SynchronizeCore(); }
        finally { _clockMutationDepth--; PublishClockEvent(); }
    }

    private void SynchronizeCore()
    {
        if (!_signalsChanged)
        {
            if (_writingImage is not null && _time - _writeStarted >= Intel8271DriveConstants.RevolutionNanoseconds)
            {
                PublishWindow(continueWriting: true);
                _motor = _chip.Motor;
                PublishClockGrouping();
            }
            return;
        }
        SynchronizeClock();
        var control = _chip.DriveControl;
        var drive = _chip.ActiveDrive;
        var head = _headSelect(control);
        _signalsChanged = false;
        if ((_previousControl & (byte)Intel8271DrivePins.Step) == 0 && (control & (byte)Intel8271DrivePins.Step) != 0
            && (control & (byte)Intel8271DrivePins.DriveSelectMask) != 0)
        {
            _tracks[drive] = Math.Clamp(_tracks[drive] + ((control & (byte)Intel8271DrivePins.Direction) != 0 ? 1 : -1), 0, byte.MaxValue);
            _cachedImage = null;
            _trackChanged = true;
            _images(drive)?.Mechanics.Seek(_tracks[drive], head);
        }
        for (var index = 0; index < Intel8271.DriveCount; index++)
        {
            var image = _images(index);
            _chip.SetReady(index, image is not null);
            _chip.SetWriteProtected(index, image?.IsReadOnly == true);
            _chip.SetTrackZero(index, _tracks[index] == 0);
            if (!_chip.Motor || drive != index) SetIndexInput(index, false);
            image?.Mechanics.SetMotor(_chip.Motor && drive == index);
            image?.Mechanics.SetActivity(drive == index && _chip.Reading, drive == index && _chip.Writing);
        }
        var enabled = (control & (byte)Intel8271DrivePins.WriteEnable) != 0;
        if (_writingImage is not null && (!enabled || drive != _writingDrive || head != _writingHead)) EndWrite();
        if (enabled && _writingImage is null && _images(drive) is { } writable)
        {
            _writingImage = writable;
            _writingDrive = drive;
            _writingTrack = _tracks[drive];
            _writingHead = head;
            _writeStarted = _time;
            _writePhase = _rotation[drive];
            _writtenPulses.Clear();
        }
        if (_writingImage is not null && _time - _writeStarted >= Intel8271DriveConstants.RevolutionNanoseconds)
            PublishWindow(continueWriting: true);
        _previousControl = control;
        _previousDrive = drive;
        _motor = _chip.Motor;
        PublishClockGrouping();
    }

    internal void Reset()
    {
        SynchronizeClock();
        _signalsChanged = true;
        EndWrite();
        _previousControl = _chip.DriveControl;
        _cachedImage = null;
        _trackChanged = true;
        _pulses = [];
        _hasReadPulse = false;
        for (var drive = 0; drive < Intel8271.DriveCount; drive++) _chip.SetWriteFault(drive, false);
        Synchronize();
    }

    internal void MediaChanged(int drive)
    {
        SynchronizeClock();
        _signalsChanged = true;
        if (_writingImage is not null && _writingDrive == drive) EndWrite();
        _cachedImage = null;
        _trackChanged = true;
        _pulses = [];
        _hasReadPulse = false;
        _chip.SetWriteFault(drive, false);
        Synchronize();
    }

    private void EnsureTrack(int drive)
    {
        _trackChanged = false;
        var image = _images(drive);
        var head = _headSelect(_chip.DriveControl);
        if (ReferenceEquals(image, _cachedImage) && _tracks[drive] == _cachedTrack && head == _cachedHead) return;
        _cachedImage = image;
        _cachedTrack = _tracks[drive];
        _cachedHead = head;
        _pulses = [];
        _nextPulse = 0;
        if (image is null) { PublishClockGrouping(); return; }
        try
        {
            var revolution = image.ReadTrack(_cachedTrack, head, Intel8271DriveConstants.EncodingId, _cellNanoseconds,
                Intel8271DriveConstants.RevolutionNanoseconds, TrackAttributes).Revolutions[0];
            uint position = 0;
            _pulses = revolution.FluxIntervalsNanoseconds.Select(interval => position = checked(position + interval)).ToArray();
            while (_nextPulse < _pulses.Length && _pulses[_nextPulse] <= _rotation[drive]) _nextPulse++;
            image.Mechanics.Seek(_cachedTrack, head);
        }
        catch (Exception error) when (error is IOException or ArgumentException or NotSupportedException)
        { _pulses = []; }
        PublishClockGrouping();
    }

    private void ReadPulse()
    {
        SynchronizeClock();
        // Le monostable externe distingue les intervalles courts et longs ; une frontière
        // exactement égale à la période entière classerait mal les raccordements déphasés.
        _chip.SetDataWindow(!_hasReadPulse || _time - _lastReadPulse >= _dataWindowThresholdNanoseconds);
        _chip.SetUnseparatedData(true);
        _readDataHigh = true;
        _lastReadPulse = _time;
        _hasReadPulse = true;
    }

    private void WriteDataChanged(bool high)
    {
        if (!high || _writingImage is null) return;
        _writtenPulses.Add(checked((uint)(_time - _writeStarted)));
    }

    private void EndWrite() => PublishWindow(continueWriting: false);

    private void PublishWindow(bool continueWriting)
    {
        if (_writingImage is not { } image) return;
        var duration = checked((uint)(_time - _writeStarted));
        var edgePulse = _writtenPulses.Count != 0 && _writtenPulses[^1] == duration;
        _writingImage = null;
        try
        {
            if (duration != 0) image.WriteTrackWindow(_writingTrack, _writingHead, Intel8271DriveConstants.EncodingId,
                _cellNanoseconds, Intel8271DriveConstants.RevolutionNanoseconds, _writePhase, duration,
                _writtenPulses.Where(offset => !continueWriting || offset < duration).ToArray(),
                TrackAttributes, includeEndingInstant: !continueWriting);
            if (continueWriting)
            {
                _writingImage = image;
                _writeStarted = _time;
                _writePhase = _rotation[_writingDrive];
            }
        }
        catch (Exception error) when (error is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
        { _signalsChanged = true; _chip.SetWriteFault(_writingDrive, true); }
        finally
        {
            _writtenPulses.Clear();
            if (_writingImage is not null && edgePulse) _writtenPulses.Add(0);
            _cachedImage = null;
            _trackChanged = true;
        }
    }
}
