using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Emulation.Interfaces;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Constants.Arm250BoardConstants;
using W = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Services;

internal sealed partial class Arm250FloppyDrive
{
    private IEmulationDiskImage? _writingImage;
    private int _writingUnit,_writingCylinder,_writingHead;
    private uint _writePhase,_writeCellNs;
    private bool _writingMfm;
    private ulong _writeStarted;
    private readonly List<uint> _pulses=[];
    private void CaptureWriteEnable(ulong halfClock, bool high)
    {
        ulong time = EventNanoseconds(halfClock);

        if (!high)
        {
            PublishWriteWindow(time);
            return;
        }

        int unit = _superIo.SelectedDrive;

        if (_writingImage is not null ||
            !Motor(unit) ||
            _images(unit) is not { IsReadOnly: false } image)
        {
            return;
        }

        MaterializeEventTimes();

        _writingImage = image;
        _writingUnit = unit;
        _writingCylinder = _cylinders[unit];
        _writingHead = _superIo.Floppy.Head;
        _writeStarted = time;

        long phase = (
            (long)_eventRotationNs +
            (long)time -
            (long)_eventStartNs) % C.RevolutionNanoseconds;

        _writePhase = (uint)(
            phase < 0
                ? phase + C.RevolutionNanoseconds
                : phase);

        _writingMfm = _superIo.Floppy.Mfm;

        _writeCellNs = (uint)(
            1_000_000_000ul /
            ((uint)_superIo.Floppy.DataRate *
             (_writingMfm ? 2u : 1u)));

        _pulses.Clear();
        image.Mechanics.SetActivity(false, true);
    }
    private void CaptureWriteData(ulong halfClock,bool high)
    {
        if (!high || _writingImage is null) return;
        long offset = checked((long)(EventNanoseconds(halfClock) - _writeStarted));
        int shift = _superIo.WritePrecompensationNanoseconds;
        offset += _superIo.Floppy.Precompensation switch
        {
            Upd765Precompensation.Early => -shift,
            Upd765Precompensation.Late => shift,
            _ => 0
        };
        _pulses.Add(checked((uint)offset));
    }
    private void PublishWriteWindow(ulong time,bool keep=false)
    {
        if(_writingImage is not {} image)return;
        uint duration=checked((uint)(time-_writeStarted));
        bool ending=_pulses.Count>0&&_pulses[^1]==duration;
        _writingImage=null;
        try
        {
            if(duration!=0)
            {
                IReadOnlyList<uint> pulses=keep&&ending?_pulses.Take(_pulses.Count-1).ToArray():_pulses;
                image.WriteTrackWindow(_writingCylinder,_writingHead,_writingMfm?W.MfmEncoding:W.FmEncoding,_writeCellNs,C.RevolutionNanoseconds,_writePhase,duration,pulses,_writingMfm?MfmAttributes:FmAttributes,includeEndingInstant:!keep);
            }
            if(keep){_writingImage=image;_writeStarted=time;_writePhase=0;}
        }
        finally
        {
            _pulses.Clear();if(keep&&ending)_pulses.Add(0);
            _track=null;
            if(!keep)image.Mechanics.SetActivity(false,false);
        }
    }
}
