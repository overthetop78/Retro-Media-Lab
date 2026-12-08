using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _batchingDma;

    private bool AdvanceLogicalDmaBatch(ref uint remaining)
    {
        if (_physicalBus is not null || _inDma || _batchingDma || InStandby || WatchdogInternalResetActive
            || _nextNonDmaEvent <= Ticks || _dmaTransaction.Phase == Sh7095DmaPhase.Idle && !DmaReady()) return false;
        uint generation = _signalGeneration;
        bool progressed = false;
        _batchingDma = true;
        try
        {
            AdvanceDma();
            while (generation == _signalGeneration
                && _dmaTransaction.Phase is Sh7095DmaPhase.Reading or Sh7095DmaPhase.Writing)
            {
                ulong next = _dmaTransaction.NextEvent;
                if (next <= Ticks || next > Ticks + remaining || next >= _nextNonDmaEvent) break;
                ulong step = next - Ticks;
                int externalLimit = _external.CyclesUntilEvent;
                if (externalLimit <= 0 || step >= (ulong)externalLimit || next >= _external.NextEventCycle) break;
                Ticks = next; _elapsedClocks += step; remaining -= (uint)step; progressed = true;
                // The shared driver retains each read/write boundary, buffered data and stop semantics.
                // Timer/register callbacks synchronize lazily through their existing public accessors.
                AdvanceDma();
                if (generation != _signalGeneration) break;
                _external.AdvanceCycles((int)step);
            }
        }
        finally { _batchingDma = false; }
        if (generation == _signalGeneration)
        {
            // A callback may already have synchronized this tick with DMA suppressed.
            // Restore its deadline even when SynchronizePeripherals can then return early.
            _nextPeripheralEvent = NextDmaEvent(_nextNonDmaEvent);
            if (progressed) SynchronizePeripherals();
        }
        return progressed;
    }
}
