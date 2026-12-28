using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Contracts;
internal sealed record AtomBoardState
{
    public required int Version { get; init; }
    public required byte[] FirmwareHash { get; init; }
    public required int TextRamBytes { get; init; }
    public required int VideoRamBytes { get; init; }
    public required byte[] Ram { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required Via6522State Via { get; init; }
    public required byte[] Ppi { get; init; }
    public required AtomKeyboardState Keyboard { get; init; }
    public required AtomVideoState Video { get; init; }
    public required AnalogTapeState Tape { get; init; }
    public required Intel8271DriveState? Disk { get; init; }
    public required AtomMediaState?[] Media { get; init; }
    public required int[] Speeds { get; init; }
    public required short[] Samples { get; init; }
    public required int VideoPhase { get; init; }
    public required int AudioPhase { get; init; }
    public required int TapePhase { get; init; }
    public required bool TapeClock { get; init; }
    public required bool TapeClockRequired { get; init; }
    public required byte Outputs { get; init; }
    public required byte InputPins { get; init; }
    public required bool Break { get; init; }
    public required double SpeakerPrevious { get; init; }
    public required double SpeakerFiltered { get; init; }
    public required long NextKeyboardInputClock { get; init; }
    public required long DiskClock { get; init; }
    public required long NextDiskClock { get; init; }
    public required bool GroupDiskClocks { get; init; }
    public required bool CanGroupDiskClocks { get; init; }
    public required bool GroupVideoClocks { get; init; }
}
internal sealed record AtomMediaState(string? Path, string Format, bool ReadOnly, long Sectors, int SectorSize, long Cylinders, int Heads);
