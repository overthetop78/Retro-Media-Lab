using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Interfaces;
using ScsiHostAdapterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Constants.ScsiHostAdapterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;

public sealed partial class ScsiHostAdapter
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte TargetData { get; init; }
        public required (byte Data, bool Driven, bool Select, bool Acknowledge, bool Reset) PublishedOutputs { get; init; }
        public required byte OutputData { get; init; }
        public required bool Select { get; init; }
        public required bool Acknowledge { get; init; }
        public required bool IrqEnabled { get; init; }
        public required bool Irq { get; init; }
        public required bool ResetAsserted { get; init; }
        public required ScsiBusSignals TargetSignals { get; init; }
    }
}
