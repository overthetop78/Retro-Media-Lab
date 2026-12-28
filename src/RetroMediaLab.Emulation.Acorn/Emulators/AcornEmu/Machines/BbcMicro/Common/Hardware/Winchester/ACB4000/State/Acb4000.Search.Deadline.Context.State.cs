using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000SearchTimingConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000SearchTimingConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000SearchDeadline
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required int ownerClock { get; init; }
        public required int sequencerClock { get; init; }
        public required long remaining { get; init; }
        public required Acb4000SearchWait expired { get; init; }
        public required Acb4000SearchWait Wait { get; init; }
    }
}
