using SystemKeyboardRepeatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Constants.SystemKeyboardRepeatConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemKeyboard.Services;

public sealed partial class SystemKeyboardRepeat
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long Delay { get; init; }
        public required long HalfPeriod { get; init; }
        public required bool AnyKeyDown { get; init; }
        public required bool Repeat { get; init; }
        public required int ClockFrequency { get; init; }
        public required long ClockCount { get; init; }
        public required bool Strobe { get; init; }
        public required long? NextClockEvent { get; init; }
    }
}
