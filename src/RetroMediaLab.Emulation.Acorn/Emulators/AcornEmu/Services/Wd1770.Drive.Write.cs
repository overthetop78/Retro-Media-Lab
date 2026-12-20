using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class Wd1770Drive
{
    private void CaptureWriteData(
        ulong halfClock,
        bool high)
    {
        if (!high || _writingImage is null)
            return;

        var when = _time
            + ((halfClock - _tickBaseHalfClock)
                * Wd1770DriveConstants.HalfNanosecondsPerSecond
                + _nanosecondFraction)
                / _siliconClock;

        _writtenPulses.Add(
            checked((uint)(when - _writeStarted)));
    }

    private void PublishWindow(bool keepWriting)
    {
        PublishWindowAt(
            _time,
            keepWriting,
            _rotation[_writingDrive],
            _revolutionPeriods[_writingDrive]);
    }

    private void PublishWindowAt(
        ulong endTime,
        bool keepWriting,
        uint nextPhase,
        uint nextPeriod)
    {
        if (_writingImage is not { } image)
            return;

        var duration = checked(
            (uint)(endTime - _writeStarted));

        var count = 0;

        while (count < _writtenPulses.Count
            && _writtenPulses[count] <= duration)
        {
            count++;
        }

        var transitions = new uint[count];

        _writtenPulses.CopyTo(
            0,
            transitions,
            0,
            count);

        var encoding = _writingDensity
            ? Wd1770DriveConstants.MfmEncoding
            : Wd1770DriveConstants.FmEncoding;

        var cell = _writingDensity
            ? Wd1770DriveConstants.MfmCellNanoseconds
            : Wd1770DriveConstants.FmCellNanoseconds;

        var attributes = _writingDensity
            ? MfmAttributes
            : FmAttributes;

        var continued = false;

        try
        {
            if (duration != 0)
            {
                image.WriteTrackWindow(
                    _writingTrack,
                    _writingSide,
                    encoding,
                    cell,
                    _writePeriod,
                    _writePhase,
                    duration,
                    transitions,
                    attributes,
                    includeEndingInstant: true);
            }

            if (!keepWriting)
                return;

            var removeCount = count;

            // Une impulsion exactement sur l'index
            // appartient également au début du morceau suivant.
            if (count > 0
                && transitions[count - 1] == duration)
            {
                removeCount--;
            }

            if (removeCount != 0)
            {
                _writtenPulses.RemoveRange(
                    0,
                    removeCount);
            }

            for (var index = 0;
                index < _writtenPulses.Count;
                index++)
            {
                _writtenPulses[index] -= duration;
            }

            _writeStarted = endTime;
            _writePhase = nextPhase;
            _writePeriod = nextPeriod;

            continued = true;
        }
        finally
        {
            if (!continued)
            {
                _writingImage = null;
                _writtenPulses.Clear();

                InvalidateTrack();
            }
        }
    }
}
