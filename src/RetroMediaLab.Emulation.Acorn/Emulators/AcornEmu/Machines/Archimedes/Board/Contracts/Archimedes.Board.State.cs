using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Contracts;

internal sealed record ArchimedesBoardState
{
    public required uint Signature { get; init; }
    public required int Version { get; init; }
    public required byte[] FirmwareHash { get; init; }
    public required int CpuClock { get; init; }
    public required int MemoryTicks { get; init; }
    public required bool StretchCycles { get; init; }
    public required int FloppyCount { get; init; }
    public required int LastBusTicks { get; init; }
    public required bool Merge { get; init; }
    public required long MasterTicks { get; init; }
    public required long CpuPhase { get; init; }
    public required int DmaTicks { get; init; }
    public required int RefreshTicks { get; init; }
    public required bool BusLocked { get; init; }
    public required bool CpuBusy { get; init; }
    public required bool Break { get; init; }
    public required double LastFrameSeconds { get; init; }
    public required byte LatchA { get; init; }
    public required byte LatchB { get; init; }
    public required int[] FloppySpeed { get; init; }
    public required int AudioPhase { get; init; }
    public required double SpeakerLeft { get; init; }
    public required double SpeakerRight { get; init; }
    public required short[] Audio { get; init; }
    public required byte[] Cpu { get; init; }
    public required byte[] Memc { get; init; }
    public required byte[] Ioc { get; init; }
    public required byte[] Vidc { get; init; }
    public required byte[] Keyboard { get; init; }
    public required byte[] Cmos { get; init; }
    public required byte[]? Serial { get; init; }
    public required byte[]? HardDisk { get; init; }
    public required Wd1770DriveState Floppy { get; init; }
    public required ArchimedesMediaState?[] Disks { get; init; }
    public required ArchimedesMediaState?[] HardDisks { get; init; }
}

internal sealed record ArchimedesMediaState(string? Path, string Format, bool ReadOnly,
    int SectorSize, long SectorCount, long Cylinders, int Heads, int SectorsPerTrack);
