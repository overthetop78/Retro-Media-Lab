using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using SystemFastCpuBusContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.SystemFastCpuBusContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5;

internal sealed partial class SystemFastCpuBus
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool ReadHigh { get; init; }
        public required bool BuffersEnabled { get; init; }
        public required bool PhaseHigh { get; init; }
        public required byte? LatchedRead { get; init; }
        public required bool RepresentedPrivateCycles { get; init; }
        public required bool Prepared { get; init; }
        public required ushort PreparedAddress { get; init; }
        public required byte PreparedValue { get; init; }
    }
}
