using System.Security.Cryptography;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Constants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Services;
internal sealed partial class AtomMachine
{
    public Type? StateType => typeof(AtomBoardState);
    private byte[] FirmwareStateHash() => SHA256.HashData(_basicOs.Concat(_floatingPoint).Concat(_extension).Concat(_dos).ToArray());
    public object CaptureState()
    {
        _fdcDrive?.AdvanceTo(_diskClock);
        return new AtomBoardState
        {
            Version = AtomStateConstants.Version,
            FirmwareHash = FirmwareStateHash(),
            TextRamBytes = _textRamBytes,
            VideoRamBytes = _videoRamBytes,
            Ram = (byte[])_ram.Clone(),
            Cpu = _cpu.CaptureState(),
            Via = _via.CaptureState(),
            Ppi = _ppi.SaveContext(),
            Keyboard = _keyboard.CaptureState(),
            Video = _video.CaptureState(),
            Tape = _tape.CaptureState(),
            Disk = _fdcDrive?.CaptureState(),
            Media = _disks.Select(MediaIdentity).ToArray(),
            Speeds = (int[])_speeds.Clone(),
            Samples = _samples.ToArray(),
            VideoPhase = _videoPhase,
            AudioPhase = _audioPhase,
            TapePhase = _tapePhase,
            TapeClock = _tapeClock,
            TapeClockRequired = _tapeClockRequired,
            Outputs = _outputs,
            InputPins = _inputPins,
            Break = _break,
            SpeakerPrevious = _speakerPrevious,
            SpeakerFiltered = _speakerFiltered,
            NextKeyboardInputClock = _nextKeyboardInputClock,
            DiskClock = _diskClock,
            NextDiskClock = _nextDiskClock,
            GroupDiskClocks = _groupDiskClocks,
            CanGroupDiskClocks = _canGroupDiskClocks,
            GroupVideoClocks = GroupVideoClocks,
        };
    }
    public void RestoreState(object state)
    {
        if (state is not AtomBoardState s || s.Version != AtomStateConstants.Version || s.FirmwareHash is null ||
            !s.FirmwareHash.AsSpan().SequenceEqual(FirmwareStateHash()) || s.TextRamBytes != _textRamBytes || s.VideoRamBytes != _videoRamBytes ||
            s.Ram?.Length != _ram.Length || s.Speeds?.Length != _speeds.Length || s.Speeds.Any(speed => speed < 0) ||
            s.Samples is null || s.Media is null || s.Media.Length != _disks.Length ||
            !s.Media.SequenceEqual(_disks.Select(MediaIdentity)) || !_cpu.CanRestoreState(s.Cpu) || !_via.CanRestoreState(s.Via) ||
            s.Ppi is null || !_ppi.CanLoadContext(s.Ppi) || !_keyboard.CanRestoreState(s.Keyboard) || !_video.CanRestoreState(s.Video) ||
            !_tape.CanRestoreState(s.Tape) || (s.Disk is null) != (_fdcDrive is null) ||
            (_fdcDrive is not null && !_fdcDrive.CanRestoreState(s.Disk!)) ||
            s.VideoPhase < 0 || s.VideoPhase >= AtomConstants.CpuClock || s.AudioPhase < 0 || s.AudioPhase >= AtomConstants.CpuClock ||
            s.TapePhase < 0 || s.TapePhase >= AtomConstants.TapeHalfPeriod || s.DiskClock < 0 ||
            !double.IsFinite(s.SpeakerPrevious) || !double.IsFinite(s.SpeakerFiltered))
            throw new ArgumentException(ErrorMessages.StateInvalid, nameof(state));
        if (_fdcDrive is not null) _fdcDrive.RestoreState(s.Disk!);
        s.Ram.CopyTo(_ram, 0); _ppi.LoadContext(s.Ppi); _via.RestoreState(s.Via);
        _keyboard.RestoreState(s.Keyboard); _video.RestoreState(s.Video); _tape.RestoreState(s.Tape);
        _cpu.RestoreState(s.Cpu);
        s.Speeds.CopyTo(_speeds, 0); _samples.Clear(); _samples.AddRange(s.Samples);
        _videoPhase = s.VideoPhase;
        _audioPhase = s.AudioPhase;
        _tapePhase = s.TapePhase;
        _tapeClock = s.TapeClock;
        _tapeClockRequired = s.TapeClockRequired;
        _outputs = s.Outputs;
        _inputPins = s.InputPins;
        _break = s.Break;
        _speakerPrevious = s.SpeakerPrevious;
        _speakerFiltered = s.SpeakerFiltered;
        _nextKeyboardInputClock = s.NextKeyboardInputClock;
        _diskClock = s.DiskClock;
        _nextDiskClock = s.NextDiskClock;
        _groupDiskClocks = s.GroupDiskClocks;
        _canGroupDiskClocks = s.CanGroupDiskClocks;
        GroupVideoClocks = s.GroupVideoClocks;
        DiskClockGroupingChanged(_canGroupDiskClocks);
        _nextDiskClock = s.NextDiskClock;
    }
    private static AtomMediaState? MediaIdentity(IEmulationDiskImage? image) => image is null ? null :
        new(image.SourcePath, image.FormatId, image.IsReadOnly, image.SectorCount, image.SectorSize, image.Cylinders, image.Heads);
}
