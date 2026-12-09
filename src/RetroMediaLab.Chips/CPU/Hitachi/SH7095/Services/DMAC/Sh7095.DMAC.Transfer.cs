using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void StartDmaSingle()
    {
        ref var t = ref _dmaTransaction;
        bool toMemory = (t.Control & 0x100) != 0;
        t.Phase = Sh7095DmaPhase.Writing; t.WordsRead = 1;
        t.NextEvent = ulong.MaxValue; _dmaAccess = Sh7095DmaAccess.Physical;
        BeginPhysicalBusTransfer(toMemory ? t.Destination : t.Source, t.Size,
            toMemory ? Sh7095BusCycleType.DmaSingleWrite : Sh7095BusCycleType.DmaSingleRead, 0);
        AdvancePhysicalBus();
    }

    private void StartDmaRead()
    {
        ref var t = ref _dmaTransaction;
        uint address = InternalDmaSourceAddress;
        if (IsForbiddenInternalDmaAddress(address))
        {
            AbandonDma(); SchedulePeripheralEvent(); return;
        }
        t.Phase = Sh7095DmaPhase.Reading;
        _dmaAccess = IsInternalDmaAddress(address) ? Sh7095DmaAccess.Internal
            : _physicalBus is not null ? Sh7095DmaAccess.Physical : Sh7095DmaAccess.Logical;
        if (_dmaAccess != Sh7095DmaAccess.Physical)
        {
            uint generation = _signalGeneration;
            ulong deadline = _dmaAccess == Sh7095DmaAccess.Internal ? InternalDmaDeadline(false) : LogicalDmaDeadline(false);
            if (generation != _signalGeneration) return;
            t.NextEvent = deadline; if (!_batchingDma) SchedulePeripheralEvent(); return;
        }
        t.NextEvent = ulong.MaxValue;
        BeginPhysicalBusTransfer(t.Source, t.Size, Sh7095BusCycleType.DmaRead, 0);
        AdvancePhysicalBus();
    }

    private uint DmaBufferedWord(int word) => word switch
    {
        0 => _dmaTransaction.Data0, 1 => _dmaTransaction.Data1,
        2 => _dmaTransaction.Data2, 3 => _dmaTransaction.Data3,
        _ => throw new ArgumentOutOfRangeException(nameof(word))
    };

    private void SetDmaBufferedWord(int word, uint data)
    {
        switch (word)
        {
            case 0: _dmaTransaction.Data0 = data; break;
            case 1: _dmaTransaction.Data1 = data; break;
            case 2: _dmaTransaction.Data2 = data; break;
            case 3: _dmaTransaction.Data3 = data; break;
            default: throw new ArgumentOutOfRangeException(nameof(word));
        }
    }

    private void StartDmaWrite()
    {
        ref var t = ref _dmaTransaction;
        if (IsForbiddenInternalDmaAddress(t.Destination))
        {
            AbandonDma(); SchedulePeripheralEvent(); return;
        }
        t.Phase = Sh7095DmaPhase.Writing;
        int bytes = t.Size == 16 ? 4 : t.Size;
        _dmaAccess = t.Destination >= 0xfffffe00 && IsInternalDmaAddress(t.Destination) ? Sh7095DmaAccess.Internal
            : _physicalBus is not null ? Sh7095DmaAccess.Physical : Sh7095DmaAccess.Logical;
        if (_dmaAccess != Sh7095DmaAccess.Physical)
        {
            uint generation = _signalGeneration;
            ulong deadline = _dmaAccess == Sh7095DmaAccess.Internal ? InternalDmaDeadline(true) : LogicalDmaDeadline(true);
            if (generation != _signalGeneration) return;
            t.NextEvent = deadline; if (!_batchingDma) SchedulePeripheralEvent(); return;
        }
        t.NextEvent = ulong.MaxValue;
        BeginPhysicalBusTransfer(t.Destination, bytes, Sh7095BusCycleType.DmaWrite, DmaBufferedWord(t.WordsWritten));
        AdvancePhysicalBus();
    }

    private bool CompleteDmaWrite()
    {
        ref var t = ref _dmaTransaction;
        int offset = 0x180 + t.Channel * 16, bytes = t.Size == 16 ? 4 : t.Size;
        t.WordsWritten++; t.Remaining--;
        bool single = (t.Control & 8) != 0, toMemory = (t.Control & 0x100) != 0;
        int destinationMode = single && !toMemory ? 0 : (int)(t.Control >> 14 & 3);
        t.Destination = unchecked(t.Destination + (uint)(destinationMode == 1 ? bytes : destinationMode == 2 ? -bytes : 0));
        int sourceMode = single && toMemory ? 0 : (int)(t.Control >> 12 & 3);
        uint nextSource = unchecked(t.Source + (uint)(t.Size == 16 ? 16 : sourceMode == 1 ? bytes : sourceMode == 2 ? -bytes : 0));
        SetIo32(offset, nextSource); SetIo32(offset + 4, t.Destination); SetIo32(offset + 8, t.Remaining & 0x00ffffff);
        if (t.Remaining == 0 && (Io32(offset + 12) & 1) != 0)
        {
            SetIo32(offset + 12, Io32(offset + 12) | 2);
            _dreqEdgePending &= (byte)~(1 << t.Channel); _dreqEdgeBurst &= (byte)~(1 << t.Channel);
            if (_batchingDma) UpdateInterrupt();
        }
        if (t.Size == 16 && t.WordsWritten < 4 && t.Remaining != 0
            && (_dmaAccess != Sh7095DmaAccess.Physical || !_busTransaction.Aborted) && !DmaBusCycleDisabled(Sh7095BusCycleType.DmaWrite)) return true;
        _nextDmaChannel = t.Channel ^ 1;
        // 9.3.3/9.3.4: fixed-priority cycle-steal admits the other channel between units.
        _dmaCycleStealPriority = (t.Control & 0x10) == 0;
        _dmaBurstOwned = (t.Control & 0x10) != 0 && DmaReady();
        _dmaAccess = Sh7095DmaAccess.Internal; t = default;
        return false;
    }
}
