using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class Wd1770Drive
{
    internal void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);

        if (ticks == 0) return;
        // Resolve changed inputs and pin edges at the same first owner tick.
        Tick();
        ticks--;
        if (ticks == 0) return;
        if (!Active && !_previousMotor && !_changed)
        {
            // No mechanical edge can occur with the motor stopped. Preserve the
            // exact rational clock phase while advancing the idle controller once.
            long fraction = _ownerFraction + (long)ticks * _ownerClockRemainder;
            long clocks = (long)ticks * _clocksPerOwnerTick + fraction / _ownerClock;
            _ownerFraction = fraction % _ownerClock;
            while (clocks > 0)
            {
                int batch = (int)Math.Min(clocks, int.MaxValue);
                Chip.Advance(batch);
                AdvanceTime(batch);
                clocks -= batch;
            }
            return;
        }
        for (var tick = 0; tick < ticks; tick++) Tick();
    }

    internal void Tick()
    {
        _ownerFraction += _ownerClockRemainder;

        var clocks = _clocksPerOwnerTick;

        if (_ownerFraction >= _ownerClock)
        {
            clocks++;
            _ownerFraction -= _ownerClock;
        }

        if (_changed)
            Synchronize();

        if (!Active && !_previousMotor)
        {
            if (_indexPin)
            {
                _indexPin = false;
                Chip.SetIndex(false);
            }

            if (_readDataPin)
            {
                _readDataPin = false;
                Chip.SetReadData(false);
            }

            Chip.Advance(clocks);

            AdvanceTime(clocks);

            return;
        }

        var accelerated =
            MechanicalSpeedPercent != Wd1770DriveConstants.NormalSpeedPercent
            && Active
            && !Drq
            && !Irq;

        if (accelerated)
        {
            clocks = MechanicalSpeedPercent == 0
                ? clocks * Wd1770DriveConstants.MaximumClockMultiplier
                : Math.Max(
                    1,
                    clocks * MechanicalSpeedPercent
                    / Wd1770DriveConstants.NormalSpeedPercent);
        }

        _tickBaseHalfClock = Chip.HalfClocks;

        var advanced = accelerated
            ? 0
            : TryAdvanceStableInputs(clocks);

        for (var clock = advanced;
            clock < clocks;
            clock++)
        {
            TickSilicon();

            if (accelerated && (Drq || Irq))
                break;
        }
    }

    private void AdvanceTime(int clocks)
    {
        _time += (ulong)clocks * _nanosecondsPerClock;

        if (_nanosecondRemainder == 0)
            return;

        _nanosecondFraction +=
            (ulong)clocks * _nanosecondRemainder;

        _time += _nanosecondFraction / _siliconClock;
        _nanosecondFraction %= _siliconClock;
    }

    private int TryAdvanceStableInputs(int clocks)
    {
        if (clocks <= 1
            || !_previousMotor
            || _nanosecondRemainder != 0
            || _carryPulse
            || _cachedTrack < 0
            || _writingImage is not null
            || _previousGate)
        {
            return 0;
        }

        var elapsed =
            (ulong)clocks * _nanosecondsPerClock;

        var lastOffset =
            elapsed - _nanosecondsPerClock;

        var rotation = _rotation[_drive];

        if ((ulong)rotation + elapsed
            >= _revolutionPeriods[_drive])
        {
            return 0;
        }

        var lastRotation = rotation + lastOffset;

        var index =
            _cachedImage is not null
            && rotation < Wd1770DriveConstants.IndexNanoseconds;

        if (index != _indexPin
            || (index && lastRotation >= Wd1770DriveConstants.IndexNanoseconds))
        {
            return 0;
        }

        if (_nextPulse < _pulses.Length
            && _pulses[_nextPulse] <= lastRotation)
        {
            return 0;
        }

        if ((_time < _readUntil) != _readDataPin
            || (_readDataPin
                && _readUntil <= _time + lastOffset))
        {
            return 0;
        }

        var advanced =
            Chip.AdvanceWithStableInputs(clocks);

        if (advanced == 0)
            return 0;

        elapsed =
            (ulong)advanced * _nanosecondsPerClock;

        _tickBaseHalfClock = Chip.HalfClocks;
        _time += elapsed;
        _rotation[_drive] += (uint)elapsed;

        return advanced;
    }

    private void TickSilicon()
    {
        if (_changed)
            Synchronize();

        var writeGate = false;
        if (_previousMotor)
        {
            if (_cachedTrack < 0)
                EnsureTrack();

            var indexLevel =
                _cachedImage is not null
                && _rotation[_drive] < Wd1770DriveConstants.IndexNanoseconds;

            if (indexLevel != _indexPin)
            {
                _indexPin = indexLevel;
                Chip.SetIndex(indexLevel);
            }

            writeGate = Chip.WriteGate;
            if (!writeGate)
            {
                if (_carryPulse)
                    ReadPulse();

                while (_nextPulse < _pulses.Length
                    && _pulses[_nextPulse]
                        <= _rotation[_drive])
                {
                    ReadPulse();
                    _nextPulse++;
                }
            }

            _carryPulse = false;
        }
        else if (_indexPin)
        {
            _indexPin = false;
            Chip.SetIndex(false);
        }

        var readLevel =
            _previousMotor
            && !writeGate
            && _time < _readUntil;

        if (readLevel != _readDataPin)
        {
            _readDataPin = readLevel;
            Chip.SetReadData(readLevel);
        }

        if (_changed)
            Synchronize();

        Chip.Tick();

        _tickBaseHalfClock +=
            checked((ulong)Chip.HalfClocksPerClock);

        var elapsed = _nanosecondsPerClock;

        if (_nanosecondRemainder != 0)
        {
            _nanosecondFraction += _nanosecondRemainder;

            if (_nanosecondFraction >= _siliconClock)
            {
                elapsed++;
                _nanosecondFraction -= _siliconClock;
            }
        }

        _time += elapsed;

        if (_previousMotor)
        {
            var drive = _drive;
            var position = (ulong)_rotation[drive] + elapsed;

            if (position < _revolutionPeriods[drive])
                _rotation[drive] = (uint)position;
            else
                AdvanceRotation(elapsed);
        }

        if (_changed)
            Synchronize();
    }
}
