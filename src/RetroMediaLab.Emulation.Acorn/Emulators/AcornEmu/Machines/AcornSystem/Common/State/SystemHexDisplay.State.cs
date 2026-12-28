using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;

internal sealed partial class SystemHexDisplay
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] Pixels { get; init; }
        public required long[] LitTicks { get; init; }
        public required long[] PreviousLitTicks { get; init; }
        public required long PreviousDuration { get; init; }
        public required long LastTick { get; init; }
        public required long FrameStart { get; init; }
        public required int Digit { get; init; }
        public required byte Segments { get; init; }
    }
}
