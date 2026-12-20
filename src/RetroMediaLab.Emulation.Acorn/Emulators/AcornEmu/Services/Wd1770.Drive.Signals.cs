using Wd1770DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class Wd1770Drive
{
    internal void Synchronize()
    {
        CaptureCounts();

        var positionChanged =
            _previousDrive != Drive
            || _previousSide != Side
            || _previousDensity != DoubleDensity;

        var step = Chip.Step;
        var gate = Chip.WriteGate;
        var motor = DriveMotor;

        if (!_changed
            && !positionChanged
            && step == _previousStep
            && gate == _previousGate
            && motor == _previousMotor
            && Reading == _previousReading
            && Writing == _previousWriting)
        {
            return;
        }

        _changed = false;

        if (step && !_previousStep && Selected)
        {
            var previousTrack = _tracks[Drive];

            _tracks[Drive] = Math.Clamp(
                previousTrack + (Chip.Direction ? 1 : -1),
                0,
                byte.MaxValue);

            _seeks[Drive]++;

            positionChanged |=
                previousTrack != _tracks[Drive];

            _images(Drive)?.Mechanics.Seek(
                _tracks[Drive],
                Side);
        }

        Chip.SetTrackZero(
            Selected && _tracks[Drive] == 0);

        Chip.SetWriteProtected(
            Selected && _images(Drive)?.IsReadOnly == true);

        gate = Chip.WriteGate;
        motor = DriveMotor;

        if (_writingImage is not null
            && (!gate
                || !Selected
                || !motor
                || Drive != _writingDrive
                || Side != _writingSide
                || DoubleDensity != _writingDensity
                || _tracks[_writingDrive] != _writingTrack))
        {
            PublishWindow(false);
        }

        if (positionChanged || motor != _previousMotor)
        {
            InvalidateTrack();
        }

        for (var drive = 0;
            drive < _tracks.Length;
            drive++)
        {
            var image = _images(drive);

            if (image is null)
                continue;

            image.Mechanics.SetMotor(
                motor && drive == Drive);

            image.Mechanics.SetActivity(
                Selected && drive == Drive && Reading,
                Selected && drive == Drive && Writing);
        }

        if (gate
            && Selected
            && motor
            && _writingImage is null
            && _images(Drive) is { IsReadOnly: false } writable)
        {
            EnsureTrack();

            _writingImage = writable;
            _writingDrive = Drive;
            _writingTrack = _tracks[Drive];
            _writingSide = Side;
            _writingDensity = DoubleDensity;

            _writeStarted = _time;
            _writePhase = _rotation[Drive];
            _writePeriod = _revolutionPeriods[Drive];

            _writtenPulses.Clear();

            _readUntil = 0;
            _carryPulse = false;
        }

        _previousDrive = Drive;
        _previousSide = Side;
        _previousDensity = DoubleDensity;
        _previousStep = step;
        _previousGate = gate;
        _previousMotor = motor;
        _previousReading = Reading;
        _previousWriting = Writing;
    }

    private void CaptureCounts()
    {
        _reads[Drive] +=
            Chip.DataBytesRead - _lastReads;

        _writes[Drive] +=
            Chip.DataBytesWritten - _lastWrites;

        _lastReads = Chip.DataBytesRead;
        _lastWrites = Chip.DataBytesWritten;
    }

    private void ReadPulse()
    {
        _readUntil = _time
            + (DoubleDensity
                ? Wd1770DriveConstants.MfmReadPulseNanoseconds
                : Wd1770DriveConstants.FmReadPulseNanoseconds);
    }
}
