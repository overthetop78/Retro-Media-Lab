using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive
{
    private ulong CurrentNanoseconds => _timeTicks * NanosecondsPerControllerTick;
    private uint RotationNanoseconds => (uint)(_cell * MfmCellNanoseconds + _cellRemainder * NanosecondsPerControllerTick);

    private void PrepareControllerEvent()
    {
        _eventBaseHalfClocks = _serialHalfClocks;
        _eventBaseTimeTicks = _timeTicks;
    }

    private ulong EventNanoseconds(ulong halfClock) =>
        _eventBaseTimeTicks * NanosecondsPerControllerTick +
        (halfClock - _eventBaseHalfClocks) * NanosecondsPerControllerTick / 2;

    private void CaptureWriteEnable(ulong halfClock, bool high)
    {
        ulong time = EventNanoseconds(halfClock);
        if (!high) { PublishWriteWindow(time); return; }
        if (!_motor || IsReadOnly || _writingImage is not null) return;
        _writingImage = _image;
        _writingCylinder = _cylinder;
        _writeStarted = time;
        _writePhase = (uint)((RotationNanoseconds + time - CurrentNanoseconds) % RevolutionNanoseconds);
        _writtenPulses.Clear();
        _image!.Mechanics.SetActivity(false, true);
    }

    private void CaptureWriteData(ulong halfClock, bool high)
    {
        if (!high || _writingImage is null) return;
        // Sega K963A0 sheet 1: WDATA goes directly through IC18 (7406) to CN2;
        // PS0/PS1 are not wired into this path. No speculative external shift is applied.
        _writtenPulses.Add(checked((uint)(EventNanoseconds(halfClock) - _writeStarted)));
    }

    private void PublishWriteWindow(ulong time, bool keepWriting = false)
    {
        if (_writingImage is not { } image) return;
        uint duration = checked((uint)(time - _writeStarted));
        bool endingPulse = _writtenPulses.Count != 0 && _writtenPulses[^1] == duration;
        _writingImage = null;
        try
        {
            if (duration != 0)
            {
                IReadOnlyList<uint> pulses = keepWriting && endingPulse
                    ? _writtenPulses.Take(_writtenPulses.Count - 1).ToArray() : _writtenPulses;
                image.WriteTrackWindow(_writingCylinder, 0, MfmEncoding, MfmCellNanoseconds,
                    RevolutionNanoseconds, _writePhase, duration, pulses, s_encoding,
                    includeEndingInstant: !keepWriting);
            }
            if (keepWriting)
            {
                _writingImage = image;
                _writeStarted = time;
                _writePhase = RotationNanoseconds;
            }
        }
        finally
        {
            _writtenPulses.Clear();
            if (_writingImage is not null && endingPulse) _writtenPulses.Add(0);
            _tracks[_writingCylinder] = null;
            _contextFlux[_writingCylinder] = null;
            if (!keepWriting) image.Mechanics.SetActivity(false, false);
        }
    }
}
