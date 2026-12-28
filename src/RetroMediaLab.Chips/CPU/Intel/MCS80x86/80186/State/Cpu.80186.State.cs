using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Contracts;
using ChipSelect80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.ChipSelect80186Constants;
using static RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Interrupt80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Interrupt80186Constants;
using Dma80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Dma80186Constants;
using Peripheral80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Peripheral80186Constants;
using Timer80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Timer80186Constants;
using Prefetch80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Prefetch80186Constants;
namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed class DmaChannelState
    {
        public required int Source { get; init; }
        public required int Destination { get; init; }
        public required ushort Count { get; init; }
        public required ushort Control { get; init; }
        public required bool Request { get; init; }
    }

    private sealed class TimerChannelState
    {
        public required ushort Count { get; init; }
        public required ushort MaximumA { get; init; }
        public required ushort MaximumB { get; init; }
        public required ushort Control { get; init; }
        public required bool Input { get; init; }
        public required bool Triggered { get; init; }
        public required bool Output { get; init; }
        public required int OutputDelay { get; init; }
        public required bool PendingOutput { get; init; }
        public required bool ReturnPulse { get; init; }
    }

    private sealed class ContextState
    {
        public required DmaChannelState[] Dma { get; init; }
        public required TimerChannelState[] Timers { get; init; }
        public required int Version { get; init; }
        public required bool LockPrefix { get; init; }
        public required bool RepeatBusLock { get; init; }
        public required bool HoldInput { get; init; }
        public required bool HoldAcknowledged { get; init; }
        public required ushort UpperChipSelect { get; init; }
        public required ushort LowerChipSelect { get; init; }
        public required ushort PeripheralChipSelect { get; init; }
        public required ushort MiddleChipSelect { get; init; }
        public required ushort MiddleChipSelectSize { get; init; }
        public required int ChipSelectWritten { get; init; }
        public required Cpu80186ChipSelect ActiveChipSelect { get; init; }
        public required bool LatchedAddress1 { get; init; }
        public required bool LatchedAddress2 { get; init; }
        public required ushort[] Registers { get; init; }
        public required ushort[] Segments { get; init; }
        public required ushort Flags { get; init; }
        public required ushort Start { get; init; }
        public required int SegmentOverride { get; init; }
        public required byte Repeat { get; init; }
        public required bool Halted { get; init; }
        public required int InterruptDelay { get; init; }
        public required bool SuppressSingleStep { get; init; }
        public required bool EnteredInterrupt { get; init; }
        public required int BusPenalty { get; init; }
        public required bool RepeatContinuation { get; init; }
        public required bool ContinuingRepeat { get; init; }
        public required ushort RepeatStart { get; init; }
        public required ushort RepeatSegment { get; init; }
        public required byte SuspendedOpcode { get; init; }
        public required ushort SuspendedEnd { get; init; }
        public required int SuspendedSegmentOverride { get; init; }
        public required byte SuspendedRepeat { get; init; }
        public required bool Waiting { get; init; }
        public required bool NmiLevel { get; init; }
        public required bool NmiPending { get; init; }
        public required bool PrefixPending { get; init; }
        public required bool PrefixTrace { get; init; }
        public required ushort IP { get; init; }
        public required long Cycles { get; init; }
        public required bool InterruptPending { get; init; }
        public required byte InterruptVector { get; init; }
        public required bool CoprocessorBusy { get; init; }
        public required bool DmaBusReleased { get; init; }
        public required int LastDmaChannel { get; init; }
        public required ushort[] InterruptControls { get; init; }
        public required ushort InterruptRequest { get; init; }
        public required ushort InterruptStatus { get; init; }
        public required ushort InterruptInService { get; init; }
        public required ushort InterruptPriorityMask { get; init; }
        public required byte InterruptVectorBase { get; init; }
        public required byte LastPollVector { get; init; }
        public required byte ExternalInterruptLevels { get; init; }
        public required ushort PeripheralRelocation { get; init; }
        public required byte[] Prefetch { get; init; }
        public required int PrefetchHead { get; init; }
        public required int PrefetchCount { get; init; }
        public required ushort PrefetchSegment { get; init; }
        public required ushort PrefetchHeadOffset { get; init; }
        public required ushort PrefetchFillOffset { get; init; }
        public required bool PrefetchPending { get; init; }
        public required bool PrefetchDiscardPending { get; init; }
        public required int PrefetchPendingAddress { get; init; }
        public required int PrefetchPendingBytes { get; init; }
        public required int PrefetchPendingClocks { get; init; }
        public required int PrefetchStalls { get; init; }
        public required int PrefetchAdvancedClocks { get; init; }
        public required int ExecutionBusClocks { get; init; }
        public required int ExecutionWaitClocks { get; init; }
        public required bool IsInstructionFetch { get; init; }
        public required bool ResetInput { get; init; }
        public required bool ResetOutput { get; init; }
        public required int ResetReleaseHalfClocks { get; init; }
        public required int ClockHalfPhase { get; init; }
        public required int TimerClockPhase { get; init; }
        public required int TimerActiveMask { get; init; }
        public required bool TimerDmaRequest { get; init; }
    }
}
