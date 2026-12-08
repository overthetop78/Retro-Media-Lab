using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void WaitForPhysicalBusIdle(uint generation)
    {
        if (_processingPhysicalBus) throw new InvalidOperationException("A physical transfer callback cannot recursively start another transfer on the same bus.");
        bool previousRequest = _cpuPhysicalBusPending;
        if (!previousRequest) AdvanceDma();
        _cpuPhysicalBusPending = true;
        try
        {
            while (_busTransaction.Phase != Sh7095BscPhase.Idle || MemoryCommandPending || PhysicalDmaOwnsBus)
                AdvanceToPhysicalBusEvent(generation);
        }
        finally { _cpuPhysicalBusPending = previousRequest; }
    }

    private void AdvanceToPhysicalBusEvent(uint generation)
    {
        ulong deadline = NextDmaEvent(NextPhysicalBusEvent(ulong.MaxValue));
        if (deadline == ulong.MaxValue) throw new InvalidOperationException("The external bus must provide its next signal event while unavailable.");
        int clocks = (int)Math.Min(int.MaxValue, deadline > Ticks ? deadline - Ticks : 0);
        if (clocks == 0) AdvanceCycles(0);
        else Cpu.Idle(clocks);
        if (generation != _signalGeneration)
        {
            if (_executingCpu) AbortCpuTransition();
            throw new InvalidOperationException("The physical transfer was superseded by a host reset or restore.");
        }
    }

    private ulong NextPhysicalBusEvent(ulong next) => _busTransaction.Phase == Sh7095BscPhase.Idle
        ? MemoryCommandPending ? Math.Min(next, Ticks) : next
        : _busTransaction.Phase == Sh7095BscPhase.AwaitingBus && DmaBusRequestStopped(_busTransaction.Type)
            ? Math.Min(next, Ticks) : Math.Min(next, _busTransaction.NextEvent);

    private void AdvancePhysicalBus()
    {
        if (_physicalBus is null || _processingPhysicalBus) return;
        if (_busTransaction.Phase == Sh7095BscPhase.Idle && !BeginPendingMemoryCommand()) return;
        if (_busTransaction.NextEvent > Ticks && !(_busTransaction.Phase == Sh7095BscPhase.AwaitingBus
            && DmaBusRequestStopped(_busTransaction.Type))) return;
        _processingPhysicalBus = true;
        try
        {
            ref var t = ref _busTransaction;
            switch (t.Phase)
            {
                case Sh7095BscPhase.AwaitingBus:
                    if (DmaBusRequestStopped(t.Type))
                    {
                        // No grant or bus edge occurred: preserve the previous completed access history.
                        t.Aborted = true; t.Phase = Sh7095BscPhase.Idle; t.NextEvent = ulong.MaxValue; return;
                    }
                    bool shared = _busSlave == true || (t.Bcr1 & 0x400) == 0 || t.Area == 2;
                    if (shared && _selfRefreshAreas == 0 && !_physicalBus.BusAvailable)
                    {
                        ulong next = _physicalBus.NextSignalEvent;
                        if (next <= Ticks) throw new InvalidOperationException("An unavailable external bus must advance its signal deadline.");
                        _sdramOpen = 0; _dramOpen = false; _previousBusArea = -1;
                        t.NextEvent = next; return;
                    }
                    if (IsMemoryCommand(t.Type)) { StartMemoryCommand(); return; }
                    int idle = BusTurnaroundClocks(t.Area, t.Write, _previousBusArea, _previousBusWrite, _previousBusEnd, Ticks, t.Wcr);
                    if (idle != 0) { t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = Ticks + (uint)idle; return; }
                    StartPhysicalMemoryAccess();
                    break;
                case Sh7095BscPhase.Precharge: StartPhysicalMemoryAccess(); break;
                case Sh7095BscPhase.Activating: StartPhysicalBeat(); break;
                case Sh7095BscPhase.Transferring: CompletePhysicalBeat(); break;
                case Sh7095BscPhase.Discarding: FinishPhysicalBusTransfer(); break;
                case Sh7095BscPhase.CommandPrecharge: IssueMemoryCommand(); break;
                case Sh7095BscPhase.Refreshing: CompleteMemoryCommand(); break;
                case Sh7095BscPhase.Completing: FinishPhysicalBusTransfer(); break;
                default: throw new InvalidOperationException("Unsupported physical BSC phase.");
            }
        }
        finally
        {
            _processingPhysicalBus = false;
            if (_pendingBusReset != 0 && _busTransaction.Phase == Sh7095BscPhase.Idle)
            {
                Sh7095ResetOrigin origin = _pendingBusReset == 2 ? Sh7095ResetOrigin.Watchdog : Sh7095ResetOrigin.External;
                _pendingBusReset = 0;
                ResetCore(Sh7095ResetType.Manual, origin);
            }
            // A reset from the completed-beat callback must unwind before fetching reset vectors.
            if (!_executingCpu && !_inDma && _cpuTransition != CpuTransition.None) CompleteCpuTransition();
        }
    }

    private void StartPhysicalMemoryAccess()
    {
        ref var t = ref _busTransaction;
        if (IsMemoryCommand(t.Type)) { StartMemoryCommand(); return; }
        if (DmaBusCycleDisabled(t.Type))
        { t.Aborted = true; t.Phase = Sh7095BscPhase.Idle; t.NextEvent = ulong.MaxValue; return; }
        if ((_selfRefreshAreas & (1 << t.Area)) != 0)
            throw new InvalidOperationException("Clear memory self-refresh before accessing that memory area.");
        if (t.Memory == Sh7095BscMemory.Sdram) StartSdramAccess();
        else if (t.Memory is Sh7095BscMemory.Dram or Sh7095BscMemory.PseudoSram) StartDramAccess();
        else StartPhysicalBeat();
    }
}
