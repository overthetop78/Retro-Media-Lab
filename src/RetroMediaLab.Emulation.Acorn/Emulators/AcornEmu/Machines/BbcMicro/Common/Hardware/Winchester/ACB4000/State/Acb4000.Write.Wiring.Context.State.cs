using Acb4000WriteWiringContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteWiringContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

internal sealed partial class Acb4000WriteWiring
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool dataCellPending { get; init; }
        public required byte pair { get; init; }
        public required bool writeGate { get; init; }
        public required bool started { get; init; }
    }
}
