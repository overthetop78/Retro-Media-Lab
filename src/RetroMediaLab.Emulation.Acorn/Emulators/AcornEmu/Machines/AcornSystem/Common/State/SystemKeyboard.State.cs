using SystemKeyboardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemKeyboardConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;

internal sealed partial class SystemKeyboard
{
    private sealed class ContextState
    {
        public required byte[]? OutputCircuit { get; init; }
        public required int Version { get; init; }
        public required EmulationKey Active { get; init; }
        public required bool CapsLock { get; init; }
        public required bool ShiftLock { get; init; }
        public required bool AsciiKeyboard { get; init; }
        public required int Selection { get; init; }
        public required byte[] Matrix { get; init; }
        public required EmulationKey[] KeysSnapshot { get; init; }
    }
}
