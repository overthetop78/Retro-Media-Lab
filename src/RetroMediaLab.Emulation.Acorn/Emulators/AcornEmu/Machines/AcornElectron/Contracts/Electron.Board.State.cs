using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Contracts;
internal sealed record ElectronBoardState
{
    public required int Version { get; init; }
    public required byte[] FirmwareHash { get; init; }
    public required byte[] Ram { get; init; }
    public required Cpu6502State Cpu { get; init; }
    public required EmulationKey[] Keyboard { get; init; }
    public required AnalogTapeState Tape { get; init; }
    public required byte[] Ula { get; init; }
    public required short[] Audio { get; init; }
    public required int AudioPhase { get; init; }
    public required long Ticks { get; init; }
    public required bool Break { get; init; }
    public required bool CpuPrepared { get; init; }
    public required byte RamRow { get; init; }
    public required byte RamInput { get; init; }
    public required bool RamRasHigh { get; init; }
    public required bool RamCasHigh { get; init; }
}
