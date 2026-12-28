using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] program { get; init; }
        public required byte[] stack { get; init; }
        public required byte state { get; init; }
        public required byte branch { get; init; }
        public required byte operation { get; init; }
        public required byte events { get; init; }
        public required byte incoming { get; init; }
        public required byte reference { get; init; }
        public required byte currentNext { get; init; }
        public required byte currentControl { get; init; }
        public required byte currentCount { get; init; }
        public required byte currentData { get; init; }
        public required int bit { get; init; }
        public required int remaining { get; init; }
        public required int stackCount { get; init; }
        public required bool index { get; init; }
        public required bool sector { get; init; }
        public required bool input { get; init; }
        public required bool equal { get; init; }
        public required bool low { get; init; }
        public required bool eccError { get; init; }
        public required bool branchActive { get; init; }
        public required bool amActive { get; init; }
        public required bool carry { get; init; }
        public required bool eccEnabled { get; init; }
        public required bool writeGatePending { get; init; }
        public required bool resetWritePending { get; init; }
        public required bool waitingForReadSync { get; init; }
        public required bool clockedBufferTransfers { get; init; }
        public required bool bufferReadRequested { get; init; }
        public required bool bufferReadReady { get; init; }
        public required bool bufferWriteRequested { get; init; }
        public required byte bufferReadValue { get; init; }
        public required byte lastBufferValue { get; init; }
        public required bool ReadGate { get; init; }
        public required bool WriteGate { get; init; }
        public required bool NrzOutput { get; init; }
        public required int OutputBitRing { get; init; }
        public required bool AddressMarkOutputWindow { get; init; }
        public required bool ReadFieldCompleted { get; init; }
        public required bool ReadFieldEccValid { get; init; }
        public required ulong TransferByteCount { get; init; }
        public required uint FieldDataByteCount { get; init; }
    }
}
