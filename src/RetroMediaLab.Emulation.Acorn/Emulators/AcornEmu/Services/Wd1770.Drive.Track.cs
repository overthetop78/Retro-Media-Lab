using System.IO;
using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class Wd1770Drive
{
    private void InvalidateTrack()
    {
        _cachedDrive = -1;
        _cachedTrack = -1;
        _cachedSide = -1;
        _cachedImage = null;

        _cachedRevolutionPeriods = [];
        _cachedRevolutionPulses = [];

        _pulses = [];
        _nextPulse = 0;

        _readUntil = 0;
        _carryPulse = false;
    }

    private void EnsureTrack(bool preserveAngle = true)
    {
        var track = _tracks[_drive];
        var density = DoubleDensity;

        if (_cachedDrive == _drive
            && _cachedTrack == track
            && _cachedSide == _side
            && _cachedDensity == density
            && _cachedRevolutionPeriods.Length != 0)
        {
            return;
        }

        var image = _images(_drive);

        uint[] periods = [Wd1770DriveConstants.RevolutionNanoseconds];
        uint[][] pulses = [[]];

        if (image is not null)
        {
            try
            {
                var physicalTrack = image.ReadTrack(
                    track,
                    _side,
                    EncodingId,
                    CellNanoseconds,
                    Wd1770DriveConstants.RevolutionNanoseconds,
                    Attributes);

                var revolutions = physicalTrack.Revolutions;

                periods = new uint[revolutions.Count];
                pulses = new uint[revolutions.Count][];

                for (var index = 0;
                    index < revolutions.Count;
                    index++)
                {
                    var revolution = revolutions[index];
                    var period = revolution.IndexTimeNanoseconds;
                    var intervals =
                        revolution.FluxIntervalsNanoseconds;

                    var transitions = new uint[intervals.Count];

                    ulong position = 0;

                    for (var pulse = 0;
                        pulse < transitions.Length;
                        pulse++)
                    {
                        position += intervals[pulse];

                        if (position > period)
                        {
                            throw new InvalidDataException(
                                nameof(revolution));
                        }

                        transitions[pulse] = (uint)position;
                    }

                    periods[index] = period;
                    pulses[index] = transitions;
                }
            }
            catch (Exception error)
                when (error is ArgumentException
                    or NotSupportedException)
            {
                periods = [Wd1770DriveConstants.RevolutionNanoseconds];
                pulses = [[]];
            }
        }

        _cachedImage = image;
        _cachedDrive = _drive;
        _cachedTrack = track;
        _cachedSide = _side;
        _cachedDensity = density;

        _cachedRevolutionPeriods = periods;
        _cachedRevolutionPulses = pulses;

        SelectRevolution(preserveAngle);
    }

    private void SelectRevolution(bool preserveAngle)
    {
        var index = (int)(
            _revolutionNumbers[_drive]
            % (ulong)_cachedRevolutionPeriods.Length);

        var previousPeriod = _revolutionPeriods[_drive];
        var period = _cachedRevolutionPeriods[index];

        if (preserveAngle && previousPeriod != period)
        {
            _rotation[_drive] = (uint)(
                (ulong)_rotation[_drive]
                * period
                / previousPeriod);
        }

        _revolutionPeriods[_drive] = period;

        _pulses = _cachedRevolutionPulses[index];
        _nextPulse = 0;

        if (!preserveAngle)
            return;

        var position = _rotation[_drive];

        var low = 0;
        var high = _pulses.Length;

        while (low < high)
        {
            var middle = low + (high - low) / 2;

            if (_pulses[middle] < position)
                low = middle + 1;
            else
                high = middle;
        }

        _nextPulse = low;
    }
}
