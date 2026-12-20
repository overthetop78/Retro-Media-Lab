using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Sh7095DmaAccess _dmaAccess;
    private bool _dmaBurstOwned, _cpuPhysicalBusPending;
    private bool PhysicalDmaOwnsBus => _physicalBus is not null && (_dmaBurstOwned
        || _dmaTransaction.Phase is Sh7095DmaPhase.Reading or Sh7095DmaPhase.Writing or Sh7095DmaPhase.Completing);

    private ulong NextDmaEvent(ulong next)
    {
        if (_inDma) return next;
        ref var t = ref _dmaTransaction;
        if (t.Phase == Sh7095DmaPhase.Idle && (!DmaReady() || _cpuPhysicalBusPending && !_dmaBurstOwned)) return next;
        if (t.Phase is Sh7095DmaPhase.Reading or Sh7095DmaPhase.Writing)
            return _dmaAccess == Sh7095DmaAccess.Physical ? _busTransaction.Phase == Sh7095BscPhase.Idle ? Math.Min(next, Ticks) : next
                : Math.Min(next, t.NextEvent);
        if (_busTransaction.Phase != Sh7095BscPhase.Idle || _physicalReplyPending) return next;
        return Math.Min(next, Ticks);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void AdvanceDma()
    {
        if (_inDma) return;
        if (_dmaTransaction.Phase == Sh7095DmaPhase.Idle && !DmaReady())
        {
            _dmaBurstOwned = false;
            return;
        }
        AdvanceDmaCore();
    }

    private void AdvanceDmaCore()
    {
        uint generationAtEntry = _signalGeneration;
        _inDma = true;
        try
        {
            while (true)
            {
                if (generationAtEntry != _signalGeneration) return;
                ref var t = ref _dmaTransaction;
                switch (t.Phase)
                {
                    case Sh7095DmaPhase.Idle:
                        if (!DmaReady()) { _dmaBurstOwned = false; return; }
                        if (_cpuPhysicalBusPending && !_dmaBurstOwned) return;
                        if (!TrySelectDmaTransaction(out t)) { _dmaBurstOwned = false; return; }
                        continue;
                    case Sh7095DmaPhase.AwaitingBus:
                        if (DmaBusRequestStopped(Sh7095BusCycleType.DmaRead)) { AbandonDma(); continue; }
                        if (_busTransaction.Phase != Sh7095BscPhase.Idle || _physicalReplyPending || MemoryCommandPending) return;
                        if ((t.Control & 8) != 0) StartDmaSingle();
                        else StartDmaRead();
                        if (_dmaAccess == Sh7095DmaAccess.Physical && _busTransaction.Phase == Sh7095BscPhase.Idle) continue;
                        return;
                    case Sh7095DmaPhase.Reading:
                        if (_dmaAccess == Sh7095DmaAccess.Physical)
                        {
                            if (_busTransaction.Phase != Sh7095BscPhase.Idle) return;
                            if (_busTransaction.Aborted) { AbandonDma(); continue; }
                            CopyPhysicalDmaRead();
                            if (UbcEnabled)
                                for (int word = 0; word < t.WordsRead; word++)
                                    ObserveUbcCycle(t.Source + (uint)(word * 4), DmaBufferedWord(word), t.Size == 16 ? 4 : t.Size, false, true);
                        }
                        else
                        {
                            if (t.NextEvent > Ticks) return;
                            if (_dmaAccess == Sh7095DmaAccess.Logical && _external is ISh2ReadWaitBus wait
                                && wait.ReadWaitEnabled && wait.ShouldWaitForRead(
                                    t.Source + (t.Size == 16 ? (uint)t.WordsRead * 4 : 0),
                                    t.Size == 16 ? sizeof(uint) : t.Size))
                            {
                                t.NextEvent = Ticks + 1;
                                return;
                            }
                            uint generation = _signalGeneration;
                            uint data = _dmaAccess == Sh7095DmaAccess.Internal ? ReadInternalDmaData() : ReadLogicalDmaData();
                            if (generation != _signalGeneration) return;
                            if (UbcEnabled) ObserveUbcCycle(t.Source + (t.Size == 16 ? (uint)t.WordsRead * 4 : 0), data, t.Size == 16 ? 4 : t.Size, false, true);
                            SetDmaBufferedWord(t.WordsRead, data); t.WordsRead++;
                            if (t.Size == 16 && t.WordsRead < 4)
                            {
                                if (DmaBusCycleDisabled(Sh7095BusCycleType.DmaRead)) { AbandonDma(); continue; }
                                StartDmaRead(); return;
                            }
                        }
                        if (DmaBusCycleDisabled(Sh7095BusCycleType.DmaRead)) { AbandonDma(); continue; }
                        StartDmaWrite(); return;
                    case Sh7095DmaPhase.Writing:
                        if (_dmaAccess == Sh7095DmaAccess.Physical)
                        {
                            if (_busTransaction.Phase != Sh7095BscPhase.Idle) return;
                            if (_busTransaction.Aborted && _busTransaction.Completed < _busTransaction.Length)
                            { AbandonDma(); continue; }
                        }
                        else
                        {
                            if (t.NextEvent > Ticks) return;
                            uint generation = _signalGeneration;
                            if (_dmaAccess == Sh7095DmaAccess.Internal) WriteInternalDmaData(DmaBufferedWord(t.WordsWritten));
                            else WriteLogicalDmaData();
                            if (generation != _signalGeneration) return;
                        }
                        if (UbcEnabled)
                        {
                            bool single = (t.Control & 8) != 0, write = !single || (t.Control & 0x100) != 0;
                            uint address = write ? t.Destination : t.Source;
                            uint data = single ? _busTransaction.Data0 : DmaBufferedWord(t.WordsWritten);
                            ObserveUbcCycle(address, data, t.Size == 16 ? 4 : t.Size, write, true);
                        }
                        if (CompleteDmaWrite()) { StartDmaWrite(); return; }
                        if (_cpuPhysicalBusPending && !_dmaBurstOwned) return;
                        continue;
                    default: throw new InvalidOperationException("Unsupported DMA transaction phase.");
                }
            }
        }
        finally
        {
            _inDma = false;
            if (generationAtEntry != _signalGeneration) SchedulePeripheralEvent();
            if (!_executingCpu && _cpuTransition != CpuTransition.None) CompleteCpuTransition();
        }
    }
}
