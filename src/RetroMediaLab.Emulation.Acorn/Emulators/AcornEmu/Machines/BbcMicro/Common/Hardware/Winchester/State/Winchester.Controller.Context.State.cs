using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class WinchesterController
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] host { get; init; }
        public required byte[] target { get; init; }
        public required byte[] signals { get; init; }
        public required int[] speeds { get; init; }
        public required int clockFraction { get; init; }
        public required uint deferredIdleTicks { get; init; }
        public required bool canDeferClock { get; init; }
        public required bool normalSpeedIdle { get; init; }
        public required bool targetOutputsChanged { get; init; }
        public required bool initiatorOutputsChanged { get; init; }
        public required long ClockTicks { get; init; }
    }
}
