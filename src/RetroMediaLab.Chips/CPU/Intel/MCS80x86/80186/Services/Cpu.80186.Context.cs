using System.IO;
using System.Text.Json;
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
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = ChipSelect80186Constants.StateVersion,
        Timers = _timers.Select(channel => new TimerChannelState
        {
            Count = channel.Count,
            MaximumA = channel.MaximumA,
            MaximumB = channel.MaximumB,
            Control = channel.Control,
            Input = channel.Input,
            Triggered = channel.Triggered,
            Output = channel.Output,
            OutputDelay = channel.OutputDelay,
            PendingOutput = channel.PendingOutput,
            ReturnPulse = channel.ReturnPulse,
        }).ToArray(),
        Dma = _dma.Select(channel => new DmaChannelState
        {
            Source = channel.Source,
            Destination = channel.Destination,
            Count = channel.Count,
            Control = channel.Control,
            Request = channel.Request,
        }).ToArray(),
        LockPrefix = _lockPrefix,
        RepeatBusLock = _repeatBusLock,
        HoldInput = HoldInput,
        HoldAcknowledged = HoldAcknowledged,
        UpperChipSelect = _upperChipSelect,
        LowerChipSelect = _lowerChipSelect,
        PeripheralChipSelect = _peripheralChipSelect,
        MiddleChipSelect = _middleChipSelect,
        MiddleChipSelectSize = _middleChipSelectSize,
        ChipSelectWritten = _chipSelectWritten,
        ActiveChipSelect = ActiveChipSelect,
        LatchedAddress1 = LatchedAddress1,
        LatchedAddress2 = LatchedAddress2,
        Registers = _registers,
        Segments = _segments,
        Flags = _flags,
        Start = _start,
        SegmentOverride = _segmentOverride,
        Repeat = _repeat,
        Halted = _halted,
        InterruptDelay = _interruptDelay,
        SuppressSingleStep = _suppressSingleStep,
        EnteredInterrupt = _enteredInterrupt,
        BusPenalty = _busPenalty,
        RepeatContinuation = _repeatContinuation,
        ContinuingRepeat = _continuingRepeat,
        RepeatStart = _repeatStart,
        RepeatSegment = _repeatSegment,
        SuspendedOpcode = _suspendedOpcode,
        SuspendedEnd = _suspendedEnd,
        SuspendedSegmentOverride = _suspendedSegmentOverride,
        SuspendedRepeat = _suspendedRepeat,
        Waiting = _waiting,
        NmiLevel = _nmiLevel,
        NmiPending = _nmiPending,
        PrefixPending = _prefixPending,
        PrefixTrace = _prefixTrace,
        IP = IP,
        Cycles = Cycles,
        InterruptPending = InterruptPending,
        InterruptVector = InterruptVector,
        CoprocessorBusy = CoprocessorBusy,
        DmaBusReleased = _dmaBusReleased,
        LastDmaChannel = _lastDmaChannel,
        InterruptControls = _interruptControls,
        InterruptRequest = _interruptRequest,
        InterruptStatus = _interruptStatus,
        InterruptInService = _interruptInService,
        InterruptPriorityMask = _interruptPriorityMask,
        InterruptVectorBase = _interruptVectorBase,
        LastPollVector = _lastPollVector,
        ExternalInterruptLevels = _externalInterruptLevels,
        PeripheralRelocation = _peripheralRelocation,
        Prefetch = _prefetch,
        PrefetchHead = _prefetchHead,
        PrefetchCount = _prefetchCount,
        PrefetchSegment = _prefetchSegment,
        PrefetchHeadOffset = _prefetchHeadOffset,
        PrefetchFillOffset = _prefetchFillOffset,
        PrefetchPending = _prefetchPending,
        PrefetchDiscardPending = _prefetchDiscardPending,
        PrefetchPendingAddress = _prefetchPendingAddress,
        PrefetchPendingBytes = _prefetchPendingBytes,
        PrefetchPendingClocks = _prefetchPendingClocks,
        PrefetchStalls = _prefetchStalls,
        PrefetchAdvancedClocks = _prefetchAdvancedClocks,
        ExecutionBusClocks = _executionBusClocks,
        ExecutionWaitClocks = _executionWaitClocks,
        IsInstructionFetch = IsInstructionFetch,
        ResetInput = _resetInput,
        ResetOutput = _resetOutput,
        ResetReleaseHalfClocks = _resetReleaseHalfClocks,
        ClockHalfPhase = _clockHalfPhase,
        TimerClockPhase = _timerClockPhase,
        TimerActiveMask = _timerActiveMask,
        TimerDmaRequest = _timerDmaRequest,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != ChipSelect80186Constants.StateVersion ||
            s.Registers is null || s.Registers.Length != _registers.Length ||
            s.Segments is null || s.Segments.Length != _segments.Length ||
            s.InterruptControls is null || s.InterruptControls.Length != _interruptControls.Length ||
            s.Prefetch is null || s.Prefetch.Length != _prefetch.Length) throw new InvalidDataException();
        if (s.Dma is null || s.Dma.Length != _dma.Length || s.Dma.Any(channel => channel is null)) throw new InvalidDataException();
        if (s.Timers is null || s.Timers.Length != _timers.Length || s.Timers.Any(channel => channel is null)) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        ReleaseExecutionResources();
        for (var index = 0; index < _timers.Length; index++)
        {
            _timers[index].Count = s.Timers[index].Count;
            _timers[index].MaximumA = s.Timers[index].MaximumA;
            _timers[index].MaximumB = s.Timers[index].MaximumB;
            _timers[index].Control = s.Timers[index].Control;
            _timers[index].Input = s.Timers[index].Input;
            _timers[index].Triggered = s.Timers[index].Triggered;
            _timers[index].Output = s.Timers[index].Output;
            _timers[index].OutputDelay = s.Timers[index].OutputDelay;
            _timers[index].PendingOutput = s.Timers[index].PendingOutput;
            _timers[index].ReturnPulse = s.Timers[index].ReturnPulse;
        }
        for (var index = 0; index < _dma.Length; index++)
        {
            _dma[index].Source = s.Dma[index].Source;
            _dma[index].Destination = s.Dma[index].Destination;
            _dma[index].Count = s.Dma[index].Count;
            _dma[index].Control = s.Dma[index].Control;
            _dma[index].Request = s.Dma[index].Request;
        }
        AbandonPortable80186();
        _lockPrefix = s.LockPrefix;
        _repeatBusLock = s.RepeatBusLock;
        HoldInput = s.HoldInput;
        HoldAcknowledged = s.HoldAcknowledged;
        _upperChipSelect = s.UpperChipSelect;
        _lowerChipSelect = s.LowerChipSelect;
        _peripheralChipSelect = s.PeripheralChipSelect;
        _middleChipSelect = s.MiddleChipSelect;
        _middleChipSelectSize = s.MiddleChipSelectSize;
        _chipSelectWritten = s.ChipSelectWritten;
        ActiveChipSelect = s.ActiveChipSelect;
        LatchedAddress1 = s.LatchedAddress1;
        LatchedAddress2 = s.LatchedAddress2;
        s.Registers.CopyTo(_registers, 0);
        s.Segments.CopyTo(_segments, 0);
        _flags = s.Flags;
        _start = s.Start;
        _segmentOverride = s.SegmentOverride;
        _repeat = s.Repeat;
        _halted = s.Halted;
        _interruptDelay = s.InterruptDelay;
        _suppressSingleStep = s.SuppressSingleStep;
        _enteredInterrupt = s.EnteredInterrupt;
        _busPenalty = s.BusPenalty;
        _repeatContinuation = s.RepeatContinuation;
        _continuingRepeat = s.ContinuingRepeat;
        _repeatStart = s.RepeatStart;
        _repeatSegment = s.RepeatSegment;
        _suspendedOpcode = s.SuspendedOpcode;
        _suspendedEnd = s.SuspendedEnd;
        _suspendedSegmentOverride = s.SuspendedSegmentOverride;
        _suspendedRepeat = s.SuspendedRepeat;
        _waiting = s.Waiting;
        _nmiLevel = s.NmiLevel;
        _nmiPending = s.NmiPending;
        _prefixPending = s.PrefixPending;
        _prefixTrace = s.PrefixTrace;
        IP = s.IP;
        Cycles = s.Cycles;
        InterruptPending = s.InterruptPending;
        InterruptVector = s.InterruptVector;
        CoprocessorBusy = s.CoprocessorBusy;
        _dmaBusReleased = s.DmaBusReleased;
        _lastDmaChannel = s.LastDmaChannel;
        s.InterruptControls.CopyTo(_interruptControls, 0);
        _interruptRequest = s.InterruptRequest;
        _interruptStatus = s.InterruptStatus;
        _interruptInService = s.InterruptInService;
        _interruptPriorityMask = s.InterruptPriorityMask;
        _interruptVectorBase = s.InterruptVectorBase;
        _lastPollVector = s.LastPollVector;
        _externalInterruptLevels = s.ExternalInterruptLevels;
        _peripheralRelocation = s.PeripheralRelocation;
        s.Prefetch.CopyTo(_prefetch, 0);
        _prefetchHead = s.PrefetchHead;
        _prefetchCount = s.PrefetchCount;
        _prefetchSegment = s.PrefetchSegment;
        _prefetchHeadOffset = s.PrefetchHeadOffset;
        _prefetchFillOffset = s.PrefetchFillOffset;
        _prefetchPending = s.PrefetchPending;
        _prefetchDiscardPending = s.PrefetchDiscardPending;
        _prefetchPendingAddress = s.PrefetchPendingAddress;
        _prefetchPendingBytes = s.PrefetchPendingBytes;
        _prefetchPendingClocks = s.PrefetchPendingClocks;
        _prefetchStalls = s.PrefetchStalls;
        _prefetchAdvancedClocks = s.PrefetchAdvancedClocks;
        _executionBusClocks = s.ExecutionBusClocks;
        _executionWaitClocks = s.ExecutionWaitClocks;
        IsInstructionFetch = s.IsInstructionFetch;
        _resetInput = s.ResetInput;
        _resetOutput = s.ResetOutput;
        _resetReleaseHalfClocks = s.ResetReleaseHalfClocks;
        _clockHalfPhase = s.ClockHalfPhase;
        _timerClockPhase = s.TimerClockPhase;
        _timerActiveMask = s.TimerActiveMask;
        _timerDmaRequest = s.TimerDmaRequest;
    }
}
