namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class Wd1770Drive
{
    private void AdvanceRotation(uint elapsed)
    {
        var position = (ulong)_rotation[_drive] + elapsed;

        while (position >= _revolutionPeriods[_drive])
        {
            var period = _revolutionPeriods[_drive];
            var remaining = position - period;

            var boundaryTime = _time - remaining;

            var carry = !Chip.WriteGate
                && _nextPulse < _pulses.Length;

            _revolutionNumbers[_drive]++;

            _rotation[_drive] = 0;

            if (_cachedRevolutionPeriods.Length == 0)
                EnsureTrack(false);
            else
                SelectRevolution(false);

            _carryPulse |= carry;

            if (_writingImage is not null)
            {
                PublishWindowAt(
                    boundaryTime,
                    true,
                    0,
                    _revolutionPeriods[_drive]);
            }

            position = remaining;
        }

        _rotation[_drive] = (uint)position;
    }
}
