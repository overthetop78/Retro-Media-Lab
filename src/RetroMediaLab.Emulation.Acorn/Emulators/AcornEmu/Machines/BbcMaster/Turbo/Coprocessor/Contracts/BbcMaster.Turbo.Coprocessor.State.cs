using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Contracts;

internal sealed record TurboBoardState
{
    public required int Version { get; init; }
    public required byte[] Ram { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required bool RomMapped { get; init; }
    public required bool ResetHeld { get; init; }
    public required long Target { get; init; }
}
