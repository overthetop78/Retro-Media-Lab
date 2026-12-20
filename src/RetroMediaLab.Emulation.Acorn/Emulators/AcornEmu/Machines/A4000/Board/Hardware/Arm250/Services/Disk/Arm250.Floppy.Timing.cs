using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250FloppyDrive
{
    private ulong _eventCoreBase,_eventCrystalBase,_eventStartNs;
    private ulong CoreHalfClocks=>_superIo.FloppyWriteSignalHalfClocks;
    private uint _eventRotationNs;
    private int _eventDivider=3;
    private ulong _eventStartCrystal;
    private int _eventRotationTicks;
    private bool _eventTimesDirty;
    // One half-tick of the 24 MHz crystal is exactly 125/6 nanoseconds.
    private static ulong HalfTicksToNanoseconds(ulong halfTicks)=>halfTicks/6*125+halfTicks%6*125/6;
    private ulong NowNanoseconds=>HalfTicksToNanoseconds(_superIo.CrystalTicks*2);
    internal void PrepareEvent()
    {
        _eventCrystalBase = _superIo.CrystalTicks;
        _eventStartCrystal = _eventCrystalBase;
        _eventRotationTicks = _rotation[_superIo.SelectedDrive];

        _eventCoreBase = CoreHalfClocks;
        _eventDivider = _superIo.FloppyClockDivider;

        _eventTimesDirty = true;
    }

    private void MaterializeEventTimes()
    {
        if (!_eventTimesDirty)
            return;

        _eventStartNs =
            HalfTicksToNanoseconds(_eventStartCrystal * 2);

        _eventRotationNs = (uint)(
            (ulong)_eventRotationTicks * 1_000_000_000 /
            Arm250BoardConstants.ReferenceClockHz);

        _eventTimesDirty = false;
    }
    private ulong EventNanoseconds(ulong coreHalfClock)=>HalfTicksToNanoseconds(
        _eventCrystalBase*2+(coreHalfClock-_eventCoreBase)*(uint)_eventDivider);

    internal void Advance(int ticks)
    {
        // Same host convenience as Wd1770Drive: never accelerate across a host-visible request.
        bool accelerated = MechanicalSpeedPercent != 100 && _superIo.FloppyActive
            && !_superIo.FloppyDrq && !_superIo.FloppyIrq;
        long remaining = accelerated
            ? Math.Max(1L, (long)ticks * (MechanicalSpeedPercent == 0
                ? RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Wd1770DriveConstants.MaximumClockMultiplier * 100
                : MechanicalSpeedPercent) / 100)
            : ticks;
        while(remaining>0)
        {
            int unit=_superIo.SelectedDrive;
            bool rotating=Motor(unit)&&_images(unit) is not null;
            bool serial=rotating&&_superIo.FloppyActive;
            int cellTicks=serial ? Arm250BoardConstants.ReferenceClockHz/((int)_superIo.FloppyDataRate*(_superIo.FloppyMfm?2:1)) : 0;
            int elapsed=(int)Math.Min(remaining,serial?cellTicks-_rotation[unit]%cellTicks:int.MaxValue);
            elapsed=(int)Math.Min(elapsed,_superIo.NextEventTicks);
            // Even while idle, split at observable INDEX edges instead of clocking every cell.
            if(rotating)
            {
                int next=_rotation[unit]<Arm250BoardConstants.IndexTicks?Arm250BoardConstants.IndexTicks:Arm250BoardConstants.RevolutionTicks;
                elapsed=Math.Min(elapsed,next-_rotation[unit]);
            }
            PrepareEvent();
            _eventCrystalBase-= _eventCrystalBase%(uint)_eventDivider;
            _superIo.Advance(elapsed);
            remaining-=elapsed;
            for(int i=0;i<4;i++)if(Motor(i))_rotation[i]=(_rotation[i]+elapsed)%Arm250BoardConstants.RevolutionTicks;
            PrepareEvent();
            if(serial && _rotation[unit]%cellTicks==0)
            {
                _superIo.FloppySetWriteClock(false);_superIo.FloppySetWriteClock(true);
                if(_superIo.FloppyHeadLoaded)
                {
                    _window=!_window;_superIo.FloppySetReadSignals(_window,false);
                    int cell=(_rotation[unit]+Arm250BoardConstants.RevolutionTicks-1)%Arm250BoardConstants.RevolutionTicks/cellTicks;
                    if(Track(cellTicks)[cell])_superIo.FloppySetReadSignals(_window,true);
                }
            }
            if(rotating&&_rotation[unit]==0)PublishWriteWindow(NowNanoseconds,true);
            UpdateIndex();
            if(accelerated && (_superIo.FloppyDrq || _superIo.FloppyIrq)) break;
        }
    }
}
