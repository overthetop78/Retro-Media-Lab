using System.IO;
using System.Text.Json;
using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Cpu6809Constants.StateVersion,
        ResetSequence = _resetSequence,
        A = A,
        B = B,
        DP = DP,
        CC = CC,
        X = X,
        Y = Y,
        U = U,
        S = S,
        PC = PC,
        Cycles = Cycles,
        IrqInput = _irqInput,
        FirqInput = _firqInput,
        NmiInput = _nmiInput,
        IrqClocked = _irqClocked,
        FirqClocked = _firqClocked,
        IrqSampled = _irqSampled,
        FirqSampled = _firqSampled,
        NmiClocked = _nmiClocked,
        InterruptClockStages = _interruptClockStages,
        InterruptsInhibited = _interruptsInhibited,
        NmiLevel = _nmiLevel,
        NmiPending = _nmiPending,
        StackInitialized = _stackInitialized,
        Sync = _sync,
        Cwai = _cwai,
        FreeRun = _freeRun,
        IndexedCycles = _indexedCycles,
        PendingPage = _pendingPage,
        WordResult = _wordResult,
        ImmediateStoreFlags = _immediateStoreFlags,
        HaltInput = _haltInput,
        HaltAcknowledged = _haltAcknowledged,
        ResetInput = _resetInput,
        ResetLatched = _resetLatched,
        ResetStarted = _resetStarted,
        DmaInput = _dmaInput,
        DmaPending = _dmaPending,
        MemoryReady = _memoryReady,
        DmaRefreshCounter = _dmaRefreshCounter,
        DmaInactiveCycles = _dmaInactiveCycles,
        ProcessorCycles = _processorCycles,
        SourceClockPhase = _sourceClockPhase,
        BusAvailable = _busAvailable,
        BusStatus = _busStatus,
        NextBusAvailable = _nextBusAvailable,
        NextBusStatus = _nextBusStatus,
        BusStatusPending = _busStatusPending,
        BusDriversReleased = _busDriversReleased,
        ClockE = _clockE,
        ClockQ = _clockQ,
        BusAddress = _busAddress,
        BusRead = _busRead,
        BusOutputData = _busOutputData,
        NextBusAddress = _nextBusAddress,
        NextBusRead = _nextBusRead,
        NextBusOutputData = _nextBusOutputData,
        InputClockCount = InputClockCount,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Cpu6809Constants.StateVersion ||
            s.Cycles < 0 || s.InputClockCount < 0 || s.ProcessorCycles < 0 ||
            s.InterruptClockStages < 0 || s.InterruptClockStages > Cpu6809Constants.InterruptClockStages ||
            s.SourceClockPhase < 0 || s.SourceClockPhase >= Cpu6809Constants.InputClockDivider) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        ReleaseExecutionResources();
        AbandonPortable6809Continuation();
        _portable6809ReplayPost = false;
        _resetSequence = s.ResetSequence;
        A = s.A;
        B = s.B;
        DP = s.DP;
        CC = s.CC;
        X = s.X;
        Y = s.Y;
        U = s.U;
        S = s.S;
        PC = s.PC;
        Cycles = s.Cycles;
        _irqInput = s.IrqInput;
        _firqInput = s.FirqInput;
        _nmiInput = s.NmiInput;
        _irqClocked = s.IrqClocked;
        _firqClocked = s.FirqClocked;
        _irqSampled = s.IrqSampled;
        _firqSampled = s.FirqSampled;
        _nmiClocked = s.NmiClocked;
        _interruptClockStages = s.InterruptClockStages;
        _interruptsInhibited = s.InterruptsInhibited;
        _nmiLevel = s.NmiLevel;
        _nmiPending = s.NmiPending;
        _stackInitialized = s.StackInitialized;
        _sync = s.Sync;
        _cwai = s.Cwai;
        _freeRun = s.FreeRun;
        _indexedCycles = s.IndexedCycles;
        _pendingPage = s.PendingPage;
        _wordResult = s.WordResult;
        _immediateStoreFlags = s.ImmediateStoreFlags;
        _haltInput = s.HaltInput;
        _haltAcknowledged = s.HaltAcknowledged;
        _resetInput = s.ResetInput;
        _resetLatched = s.ResetLatched;
        _resetStarted = s.ResetStarted;
        _dmaInput = s.DmaInput;
        _dmaPending = s.DmaPending;
        _memoryReady = s.MemoryReady;
        _dmaRefreshCounter = s.DmaRefreshCounter;
        _dmaInactiveCycles = s.DmaInactiveCycles;
        _processorCycles = s.ProcessorCycles;
        _sourceClockPhase = s.SourceClockPhase;
        _busAvailable = s.BusAvailable;
        _busStatus = s.BusStatus;
        _nextBusAvailable = s.NextBusAvailable;
        _nextBusStatus = s.NextBusStatus;
        _busStatusPending = s.BusStatusPending;
        _busDriversReleased = s.BusDriversReleased;
        _clockE = s.ClockE;
        _clockQ = s.ClockQ;
        _busAddress = s.BusAddress;
        _busRead = s.BusRead;
        _busOutputData = s.BusOutputData;
        _nextBusAddress = s.NextBusAddress;
        _nextBusRead = s.NextBusRead;
        _nextBusOutputData = s.NextBusOutputData;
        InputClockCount = s.InputClockCount;
    }
}
