using BbcMicroStateConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512;

internal sealed partial class BbcMaster512Board
{
    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => typeof(BbcMicroState);

    public object CaptureState()
    {
        CloseCoprocessorWorker();
        var masterClock = _masterClock.CaptureState();
        return new BbcMicroState
        {
            Version = BbcMicroStateConstants.Version,
            Winchester = _winchester.SaveContext(),
            Tube = _tube.CaptureState(),
            Master512 = _master512.SaveContext(),
            Turbo = null,
            MasterMemory = _masterMemory.CaptureState(),
            MasterClock = masterClock,
            Pointer = _pointer?.CaptureState(),
            PointerWakeTick = _pointerWakeTick,
            Ram = (byte[])_ram.Clone(),
            PlusMemory = null,
            CyclesPerFrame = _cyclesPerFrame,
            Cpu = Cpu.CaptureState(),
            SystemVia = _via.CaptureState(),
            UserVia = _userVia?.CaptureState(),
            Adc = _adc?.CaptureState(),
            Keyboard = _keyboard.CaptureState(),
            SidewaysRam = _roms.CaptureState(),
            MemoryExtension = _memoryExtension.CaptureState(),
            Audio = _audio.CaptureState(),
            Video = Video.CaptureState(),
            Serial = _serial.CaptureState(),
            Tape = _tape.CaptureState(),
            Disks = _disks.CaptureState(),
            Econet = _econet.CaptureState(),
            MasterClockWakeTick = _masterClockWakeTick,
            WinchesterWakeTick = _winchesterWakeTick,
            AdcWakeTick = _adcWakeTick,
            FireInputs = _fireInputs,
            TapeClockRequired = _tapeClockRequired,
            Latch = _latch,
            SoundDataBus = _soundDataBus,
            KeyboardColumn = _keyboardColumn,
            Ticks = _ticks,
            NextFrame = _nextFrame,
            Break = _break,
            InterruptSources = _interruptSources,
            NmiSources = _nmiSources,
            ViaTrailingEdgePending = _viaTrailingEdgePending,
        };
    }

    public void RestoreState(object state)
    {
        if (state is not BbcMicroState saved ||
            (saved.Winchester is null ? _winchester.Enabled : !_winchester.CanLoadContext(saved.Winchester)) || saved.Version is < 0 or > BbcMicroStateConstants.Version
            || saved.Version < 1
            || saved.Tube is null || saved.Master512 is null || !_master512.CanLoadContext(saved.Master512)
            || saved.Turbo is not null
            || saved.MasterMemory is null
            || saved.MasterClock is null
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || saved.PlusMemory is not null)
            throw new ArgumentException(nameof(state));
        CloseCoprocessorWorker();
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _masterMemory.RestoreState(saved.MasterMemory!);
        _masterClock.RestoreState(saved.MasterClock!);
        _pointer?.RestoreState(saved.Pointer!);
        _pointerWakeTick = saved.PointerWakeTick;
        _roms.RestoreState(saved.SidewaysRam);
        _memoryExtension.RestoreState(saved.MemoryExtension);
        _keyboard.RestoreState(saved.Keyboard);
        _via.RestoreState(saved.SystemVia);
        if (_userVia is not null) _userVia.RestoreState(saved.UserVia!);
        if (_adc is not null) _adc.RestoreState(saved.Adc!);
        _audio.RestoreState(saved.Audio);
        Video.RestoreState(saved.Video);
        _serial.RestoreState(saved.Serial);
        _tape.RestoreState(saved.Tape);
        _disks.RestoreState(saved.Disks);
        _econet.RestoreState(saved.Econet);
        _masterClockWakeTick = saved.MasterClockWakeTick;
        _winchesterWakeTick = saved.WinchesterWakeTick;
        _adcWakeTick = saved.AdcWakeTick;
        _fireInputs = saved.FireInputs;
        _tapeClockRequired = saved.TapeClockRequired;
        _latch = saved.Latch;
        _soundDataBus = saved.SoundDataBus;
        _keyboardColumn = saved.KeyboardColumn;
        _ticks = saved.Ticks;
        _nextFrame = saved.NextFrame;
        _break = saved.Break;
        _interruptSources = saved.InterruptSources;
        _nmiSources = saved.NmiSources;
        _viaTrailingEdgePending = saved.ViaTrailingEdgePending;
        _tube.RestoreState(saved.Tube!);
        _master512.LoadContext(saved.Master512!);
        if (saved.Winchester is not null) _winchester.LoadContext(saved.Winchester);
        Cpu.RestoreState(saved.Cpu);
    }
}
