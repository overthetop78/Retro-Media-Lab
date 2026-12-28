using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using MotorolaExecution = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Motorola6809ExecutionConstants;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Services;
using RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using KeyboardPins = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemKeyboardConstants;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Constants.AcornSystem3M6809VideoConstants;
using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809;

internal sealed partial class AcornSystem3M6809Board
{
    public Type? StateType => typeof(byte[]);
    public object CaptureState() => SaveContext();
    public void RestoreState(object state)
    {
        if (state is not byte[] context || !CanLoadContext(context))
            throw new InvalidDataException(RetroMediaLab.Emulation.Acorn.Common.Exceptions.ErrorMessages.StateInvalid);
        LoadContext(context);
    }

    private static MediaState? MediaIdentity(IEmulationDiskImage? image) => image is null ? null :
        new(image.SourcePath, image.FormatId, image.IsReadOnly, image.SectorCount, image.SectorSize, image.Cylinders, image.Heads);

    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = AcornSystem3M6809BoardContextConstants.StateVersion,
        Media = _disks.Select(MediaIdentity).ToArray(), Samples = _samples.ToArray(),
        Clock = _clock,
        Ram = _ram,
        RamMapped = _ramMapped,
        Rom = _rom,
        Basic = _basic,
        RomStart = _romStart,
        RamIo = _ramIo?.SaveContext(),
        Via = _via?.CaptureState(),
        Keyboard = _keyboard.SaveContext(),
        Tape = _tape.CaptureState(),
        TapeClockRequired = _tapeClockRequired,
        TapeInterface = _tapeInterface?.SaveContext(),
        NextTapeClock = _nextTapeClock,
        NextKeyboardClock = _nextKeyboardClock,
        TapeInputPins = _tapeInputPins,
        TapeOutputHigh = _tapeOutputHigh,
        TapeCb2Driven = _tapeCb2Driven,
        Video = _video?.SaveContext(),
        Display = _display?.SaveContext(),
        Cpu6809 = _cpu6809.SaveContext(),
        FdcDrive = _fdcDrive?.CaptureState(),
        Speeds = _speeds,
        Ticks = _ticks,
        NextFrame = _nextFrame,
        LastFrameTicks = _lastFrameTicks,
        AudioPhase = _audioPhase,
        Break = _break,
        RunningField = _runningField,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != AcornSystem3M6809BoardContextConstants.StateVersion ||
            s.Clock != _clock ||
            s.Ram is null || s.Ram.Length != _ram.Length ||
            s.RamMapped is null || s.RamMapped.Length != _ramMapped.Length ||
            !s.RamMapped.AsSpan().SequenceEqual(_ramMapped) ||
            s.Rom is null || s.Rom.Length != _rom.Length ||
            !s.Rom.AsSpan().SequenceEqual(_rom) ||
            s.Basic is null || s.Basic.Length != _basic.Length ||
            !s.Basic.AsSpan().SequenceEqual(_basic) ||
            s.RomStart != _romStart ||
            (_ramIo is null) != (s.RamIo is null) || (_ramIo is not null && !_ramIo.CanLoadContext(s.RamIo)) ||
            (_via is null) != (s.Via is null) || (_via is not null && !_via.CanRestoreState(s.Via!)) ||
            s.Keyboard is null || !_keyboard.CanLoadContext(s.Keyboard) ||
            s.Tape is null || !_tape.CanRestoreState(s.Tape!) ||
            (_tapeInterface is null) != (s.TapeInterface is null) || (_tapeInterface is not null && !_tapeInterface.CanLoadContext(s.TapeInterface)) ||
            (_video is null) != (s.Video is null) || (_video is not null && !_video.CanLoadContext(s.Video)) ||
            (_display is null) != (s.Display is null) || (_display is not null && !_display.CanLoadContext(s.Display)) ||
            s.Cpu6809 is null || !_cpu6809.CanLoadContext(s.Cpu6809) ||
            (_fdcDrive is null) != (s.FdcDrive is null) || (_fdcDrive is not null && !_fdcDrive.CanRestoreState(s.FdcDrive!)) ||
            s.Speeds is null || s.Speeds.Length != _speeds.Length) throw new InvalidDataException();
        if (s.Media is null || !s.Media.SequenceEqual(_disks.Select(MediaIdentity)) || s.Samples is null) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        _samples.Clear(); _samples.AddRange(s.Samples);

        s.Ram.CopyTo(_ram, 0);
        if (_ramIo is not null) _ramIo.LoadContext(s.RamIo);
        if (_via is not null) _via.RestoreState(s.Via!);
        _keyboard.LoadContext(s.Keyboard);
        _tape.RestoreState(s.Tape!);
        _tapeClockRequired = s.TapeClockRequired;
        if (_tapeInterface is not null) _tapeInterface.LoadContext(s.TapeInterface);
        _nextTapeClock = s.NextTapeClock;
        _nextKeyboardClock = s.NextKeyboardClock;
        _tapeInputPins = s.TapeInputPins;
        _tapeOutputHigh = s.TapeOutputHigh;
        _tapeCb2Driven = s.TapeCb2Driven;
        if (_video is not null) _video.LoadContext(s.Video);
        if (_display is not null) _display.LoadContext(s.Display);
        if (_fdcDrive is not null) _fdcDrive.RestoreState(s.FdcDrive!);
        s.Speeds.CopyTo(_speeds, 0);
        _ticks = s.Ticks;
        _nextFrame = s.NextFrame;
        _lastFrameTicks = s.LastFrameTicks;
        _audioPhase = s.AudioPhase;
        _break = s.Break;
        _runningField = s.RunningField;
        _cpu6809.LoadContext(s.Cpu6809);
    }
}
