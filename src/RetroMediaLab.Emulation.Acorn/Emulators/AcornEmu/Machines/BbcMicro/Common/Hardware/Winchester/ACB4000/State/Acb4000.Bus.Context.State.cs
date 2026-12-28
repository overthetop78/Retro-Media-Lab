using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using Acb4000BusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000Bus
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte TargetMask { get; init; }
        public required int SettleTicks { get; init; }
        public required int DeskewTicks { get; init; }
        public required int TimeoutTicks { get; init; }
        public required byte TransferredData { get; init; }
        public required bool Select { get; init; }
        public required bool Acknowledge { get; init; }
        public required bool SelectPending { get; init; }
        public required bool TransferPending { get; init; }
        public required bool WaitingAckLow { get; init; }
        public required int Delay { get; init; }
        public required int Timeout { get; init; }
        public required bool ProtocolBusy { get; init; }
        public required bool ManualBusy { get; init; }
        public required bool ManualSelect { get; init; }
        public required bool ManualDataEnabled { get; init; }
        public required byte ManualData { get; init; }
        public required byte ProtocolData { get; init; }
        public required byte InitiatorData { get; init; }
        public required bool DmaControlsData { get; init; }
        public required (bool Busy, bool Select, bool Request, bool InputOutput, bool ControlData, bool Message, byte Data) PublishedOutputs { get; init; }
        public required Acb4000BusPhase Phase { get; init; }
        public required bool Request { get; init; }
        public required bool Attention { get; init; }
        public required bool ResetAsserted { get; init; }
        public required bool TimedOut { get; init; }
        public required bool TransferCompleted { get; init; }
    }
}
