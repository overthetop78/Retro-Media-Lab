using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Enums;
namespace RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6551.Services;

public sealed partial class Mos6551
{
    private sealed class ContextState
    {
        public required uint Signature { get; init; }
        public required int Version { get; init; }
        public required long ClockPhase { get; init; }
        public required long ClockPeriod { get; init; }
        public required int Divider { get; init; }
        public required bool InternalReceiveClock { get; init; }
        public required bool InternalClockHigh { get; init; }
        public required bool ExternalReceiveClock { get; init; }
        public required bool ExternalTransmitClock { get; init; }
        public required int ExternalTransmitEdges { get; init; }
        public required int TicksPerSecond { get; init; }
        public required int CrystalClock { get; init; }
        public required byte ResetCommand { get; init; }
        public required byte Command { get; init; }
        public required byte Control { get; init; }
        public required byte Status { get; init; }
        public required byte ReceiveData { get; init; }
        public required byte TransmitData { get; init; }
        public required byte Interrupts { get; init; }
        public required bool Cts { get; init; }
        public required bool Dsr { get; init; }
        public required bool Dcd { get; init; }
        public required bool Rxd { get; init; }
        public required bool Txd { get; init; }
        public required bool ResetHeld { get; init; }
        public required bool Enabled { get; init; }
        public required bool ReceiveInterrupt { get; init; }
        public required bool TransmitInterrupt { get; init; }
        public required bool Echo { get; init; }
        public required bool Break { get; init; }
        public required int DataBits { get; init; }
        public required int Parity { get; init; }
        public required int StopTicks { get; init; }
        public required int ReceiveStep { get; init; }
        public required int ReceiveTicks { get; init; }
        public required int ReceiveValue { get; init; }
        public required bool ReceiveParity { get; init; }
        public required bool ReceiveParityError { get; init; }
        public required bool ReceiveWaitMark { get; init; }
        public required uint EchoHistory { get; init; }
        public required bool EchoDelayedRxd { get; init; }
        public required bool EchoAwaitStart { get; init; }
        public required Mos6551TransmitState TransmitState { get; init; }
        public required Mos6551TransmitOutput TransmitOutput { get; init; }
        public required byte TransmitShift { get; init; }
        public required int TransmitTicks { get; init; }
        public required int TransmitStep { get; init; }
        public required bool TransmitParity { get; init; }
        public required bool BreakPending { get; init; }
        public required bool PendingTransmitInterrupt { get; init; }
        public required bool Rts { get; init; }
        public required bool ReceiveClockOutput { get; init; }
    }
}
