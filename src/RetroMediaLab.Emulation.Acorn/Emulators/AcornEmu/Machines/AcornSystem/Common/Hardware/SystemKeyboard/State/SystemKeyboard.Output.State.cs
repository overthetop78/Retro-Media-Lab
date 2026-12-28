using SystemKeyboardOutputConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Constants.SystemKeyboardOutputConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Services;

public sealed partial class SystemKeyboardOutput
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] RepeatCircuit { get; init; }
        public required long RolloverClocks { get; init; }
        public required bool AnyKeyDown { get; init; }
        public required bool Repeat { get; init; }
        public required long? RestoreAt { get; init; }
        public required long? PublishedNext { get; init; }
        public required int Changing { get; init; }
        public required byte Data { get; init; }
    }
}
