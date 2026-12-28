using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services;

internal partial class ArchimedesArm3Board
{
    public Type? StateType => typeof(byte[]);

    public object CaptureState() => CaptureNativeContext();

    public void RestoreState(object state)
    {
        if (state is not byte[] context) throw new ArgumentException(ErrorMessages.StateInvalid, nameof(state));
        LoadNativeContext(context);
    }

    internal byte[] CaptureNativeContext() => JsonSerializer.SerializeToUtf8Bytes(new ArchimedesBoardState
    {
        Signature = ArchimedesContextConstants.Signature, Version = ArchimedesContextConstants.Version,
        FirmwareHash = _firmwareHash, CpuClock = _cpuClockHz, MemoryTicks = _memoryMasterTicks,
        StretchCycles = _stretchInternalCycles, FloppyCount = _floppyDriveCount,
        LastBusTicks = _lastBusMasterTicks, Merge = _mergeInternalCyclePending,
        MasterTicks = _masterTicks, CpuPhase = _cpuPhase, DmaTicks = _dmaTicks, RefreshTicks = _refreshTicks,
        BusLocked = _busLocked, CpuBusy = _cpuBusBusy, Break = _break, LastFrameSeconds = _lastFrameSeconds,
        LatchA = _floppyLatchA, LatchB = _floppyLatchB, FloppySpeed = _floppySpeed,
        AudioPhase = _audioPhase, SpeakerLeft = _speakerLeft, SpeakerRight = _speakerRight, Audio = _audio.ToArray(),
        Cpu = _cpu.SaveContext(), Memc = _memc.SaveContext(), Ioc = _ioc.SaveContext(), Vidc = _vidc.SaveContext(),
        Keyboard = _keyboard.SaveContext(), Cmos = _cmos.SaveContext(), Floppy = _floppy.CaptureState(),
        Serial = _serial?.SaveContext(), HardDisk = _hardDisk?.SaveContext(),
        Disks = _disks.Select(CaptureMediaIdentity).ToArray(), HardDisks = _hardDisks.Select(CaptureMediaIdentity).ToArray()
    });

    internal bool CanLoadNativeContext(ReadOnlySpan<byte> context)
    {
        try { ParseNativeContext(context); return true; }
        catch (Exception error) when (error is JsonException or IOException or InvalidDataException or ArgumentException or InvalidOperationException or OverflowException)
        { return false; }
    }

    private ArchimedesBoardState ParseNativeContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ArchimedesBoardState>(context) ?? throw new InvalidDataException(ErrorMessages.StateInvalid);
        if (s.Signature != ArchimedesContextConstants.Signature || s.Version != ArchimedesContextConstants.Version ||
            s.FirmwareHash is null || !s.FirmwareHash.AsSpan().SequenceEqual(_firmwareHash) ||
            s.CpuClock != _cpuClockHz || s.MemoryTicks != _memoryMasterTicks || s.StretchCycles != _stretchInternalCycles ||
            s.FloppyCount != _floppyDriveCount || (s.Serial is null) != (_serial is null) || (s.HardDisk is null) != (_hardDisk is null) ||
            s.LastBusTicks <= 0 || s.MasterTicks < 0 || s.CpuPhase < 0 || s.CpuPhase >= _cpuClockHz || s.DmaTicks < 0 ||
            s.BusLocked || s.CpuBusy || s.AudioPhase < 0 || s.AudioPhase >= ArchimedesBoardConstants.MasterClockHz ||
            !double.IsFinite(s.LastFrameSeconds) || s.LastFrameSeconds < 0 || !double.IsFinite(s.SpeakerLeft) || !double.IsFinite(s.SpeakerRight) ||
            s.FloppySpeed is null || s.FloppySpeed.Length != _floppySpeed.Length || s.FloppySpeed.Any(speed => speed < 0) ||
            s.Audio is null || (s.Audio.Length & 1) != 0 || s.Floppy is null ||
            s.Cpu is null || s.Memc is null || s.Ioc is null || s.Vidc is null || s.Keyboard is null || s.Cmos is null ||
            !_cpu.CanLoadContext(s.Cpu) || !_memc.CanLoadContext(s.Memc) || !_ioc.CanLoadContext(s.Ioc) ||
            !_vidc.CanLoadContext(s.Vidc) || !_keyboard.CanLoadContext(s.Keyboard) || !_cmos.CanLoadContext(s.Cmos) ||
            !_floppy.CanRestoreState(s.Floppy) || (_serial is not null && !_serial.CanLoadContext(s.Serial)) ||
            (_hardDisk is not null && !_hardDisk.CanLoadContext(s.HardDisk)) ||
            !MediaMatch(s.Disks, _disks) || !MediaMatch(s.HardDisks, _hardDisks))
            throw new InvalidDataException(ErrorMessages.StateIncompatible);
        return s;
    }

    internal void LoadNativeContext(ReadOnlySpan<byte> context)
    {
        var s = ParseNativeContext(context);
        // Validate every part before changing anything. Restore peripheral levels
        // first and IOC last, without replaying writes or manufacturing edges.
        _floppy.RestoreState(s.Floppy);
        if (_serial is not null) _serial.LoadContext(s.Serial);
        if (_hardDisk is not null) _hardDisk.LoadContext(s.HardDisk);
        _memc.LoadContext(s.Memc); _vidc.LoadContext(s.Vidc);
        _keyboard.LoadContext(s.Keyboard); _cmos.LoadContext(s.Cmos); _ioc.LoadContext(s.Ioc);
        _cpu.LoadContext(s.Cpu);
        _lastBusMasterTicks = s.LastBusTicks; _mergeInternalCyclePending = s.Merge;
        _masterTicks = s.MasterTicks; _cpuPhase = s.CpuPhase; _dmaTicks = s.DmaTicks; _refreshTicks = s.RefreshTicks;
        _busLocked = s.BusLocked; _cpuBusBusy = s.CpuBusy; _break = s.Break; _lastFrameSeconds = s.LastFrameSeconds;
        _floppyLatchA = s.LatchA; _floppyLatchB = s.LatchB; s.FloppySpeed.CopyTo(_floppySpeed, 0);
        _audioPhase = s.AudioPhase; _speakerLeft = s.SpeakerLeft; _speakerRight = s.SpeakerRight;
        _audio.Clear(); _audio.AddRange(s.Audio);
    }

    private static ArchimedesMediaState? CaptureMediaIdentity(IEmulationDiskImage? image) => image is null ? null :
        new(image.SourcePath, image.FormatId, image.IsReadOnly, image.SectorSize, image.SectorCount,
            image.Cylinders, image.Heads, image.SectorsPerTrack);

    private static bool MediaMatch(ArchimedesMediaState?[]? identities, IEmulationDiskImage?[] images)
    {
        if (identities is null || identities.Length != images.Length) return false;
        for (int i = 0; i < images.Length; i++)
            if (identities[i] != CaptureMediaIdentity(images[i])) return false;
        return true;
    }
}
