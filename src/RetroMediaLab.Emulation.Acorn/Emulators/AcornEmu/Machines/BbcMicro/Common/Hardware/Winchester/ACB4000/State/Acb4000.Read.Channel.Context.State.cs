using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Aic250MfmFormat = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Contracts.Aic250MfmFormat;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000ReadSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000ReadChannel
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] buffer { get; init; }
        public required ushort shift { get; init; }
        public required int fieldCells { get; init; }
        public required int count { get; init; }
        public required int expectedLength { get; init; }
        public required int completedLength { get; init; }
        public required bool active { get; init; }
        public required bool previousData { get; init; }
        public required bool clocksValid { get; init; }
        public required int blockSize { get; init; }
        public required Acb4000FieldKind kind { get; init; }
        public required bool nativeDataCell { get; init; }
        public required bool nativeAccepted { get; init; }
        public required bool nativeEnabled { get; init; }
        public required ulong nativeTransferStart { get; init; }
        public required bool nativeAddressMarkDetected { get; init; }
        public required bool FieldClockValid { get; init; }
        public required uint FieldSequence { get; init; }
    }
}
