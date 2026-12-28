using BbcMicroStateConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroStateConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;

internal sealed partial class BbcMasterCompactBoard
{
    // Les assemblages optionnels non raccordés ne proposent pas de sauvegarde partielle.
    public Type? StateType => typeof(BbcMicroState);

    public object CaptureState()
    {
        return new BbcMicroState
        {
            Version = BbcMicroStateConstants.Version,
            Winchester = _winchester.SaveContext(),
            Tube = null,
            Turbo = null,
            MasterMemory = _masterMemory.CaptureState(),
            MasterClock = null,
            CompactEeprom = _eeprom.SaveContext(),
            CompactJoystick = _compactJoystick.SaveContext(),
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
            MasterClockWakeTick = long.MaxValue,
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
            || saved.Tube is not null
            || saved.Turbo is not null
            || saved.MasterMemory is null
            || saved.MasterClock is not null
            || saved.CompactEeprom is null || !_eeprom.CanLoadContext(saved.CompactEeprom)
            || saved.CompactJoystick is null || !_compactJoystick.CanLoadContext(saved.CompactJoystick)
            || (_pointer is null) != (saved.Pointer is null)
            || saved.Ram?.Length != _ram.Length
            || saved.CyclesPerFrame != _cyclesPerFrame || (_userVia is null) != (saved.UserVia is null)
            || (_adc is null) != (saved.Adc is null) || saved.PlusMemory is not null)
            throw new ArgumentException(nameof(state));
        saved.Ram.CopyTo(_ram, 0);
        _ticks = saved.Ticks;
        _masterMemory.RestoreState(saved.MasterMemory!);
        _eeprom.LoadContext(saved.CompactEeprom!);
        _compactJoystick.LoadContext(saved.CompactJoystick!);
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
        if (saved.Winchester is not null) _winchester.LoadContext(saved.Winchester);
        Cpu.RestoreState(saved.Cpu);
    }
}
