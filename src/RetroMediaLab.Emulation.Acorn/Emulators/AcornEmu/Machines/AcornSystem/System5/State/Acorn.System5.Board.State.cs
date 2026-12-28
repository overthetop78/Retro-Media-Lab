using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using MosExecution = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using KeyboardPins = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemKeyboardConstants;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Constants.AcornSystem5VideoConstants;
using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5;

internal sealed partial class AcornSystem5Board
{
    private sealed record MediaState(string? Path, string Format, bool ReadOnly, long Sectors, int SectorBytes, long Cylinders, int Heads);
    private sealed class ContextState
    {
        public required MediaState?[] Media { get; init; }
        public required short[] Samples { get; init; }
        public required int Version { get; init; }
        public required int Clock { get; init; }
        public required byte[] Ram { get; init; }
        public required bool[] RamMapped { get; init; }
        public required byte[] Rom { get; init; }
        public required byte[] Basic { get; init; }
        public required int RomStart { get; init; }
        public required byte[]? RamIo { get; init; }
        public required RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts.Via6522State? Via { get; init; }
        public required byte[] Keyboard { get; init; }
        public required RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts.AnalogTapeState Tape { get; init; }
        public required bool TapeClockRequired { get; init; }
        public required byte[]? TapeInterface { get; init; }
        public required long NextTapeClock { get; init; }
        public required long NextKeyboardClock { get; init; }
        public required byte TapeInputPins { get; init; }
        public required bool TapeOutputHigh { get; init; }
        public required byte[]? Video { get; init; }
        public required byte[]? Display { get; init; }
        public required RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Contracts.Cpu6502State Cpu6502 { get; init; }
        public required RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts.Intel8271State? Fdc { get; init; }
        public required RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts.Intel8271DriveState? FdcDrive { get; init; }
        public required byte[]? FloppyBoard { get; init; }
        public required byte[]? FloppyConnector { get; init; }
        public required int[] Speeds { get; init; }
        public required long Ticks { get; init; }
        public required long NextFrame { get; init; }
        public required long LastFrameTicks { get; init; }
        public required int AudioPhase { get; init; }
        public required bool Break { get; init; }
        public required byte[]? FastClock { get; init; }
        public required byte[]? FastCpuClock { get; init; }
        public required byte[]? FastCpuBus { get; init; }
        public required long FastAdvanceBatch { get; init; }
        public required long FloppySourceCount { get; init; }
        public required bool ViaReadCanRunIndependently { get; init; }
        public required bool GroupPrivateClockPeriods { get; init; }
        public required long RepresentedPrivateClockPeriods { get; init; }
        public required bool GroupViaReadPeriods { get; init; }
        public required bool GroupIndependentBusCycles { get; init; }
        public required long RepresentedViaReadPeriods { get; init; }
        public required bool GroupActiveFloppyPeriods { get; init; }
        public required bool GroupIdleDriveInteractions { get; init; }
        public required bool GroupLineClockPeriods { get; init; }
    }
}
