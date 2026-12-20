using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void SaveContext(Span<byte> data)
    {
        if (data.Length != ContextSize) throw new ArgumentException(nameof(data));
        if (_processingPhysicalBus || _inDma || _inDackSignal || _fallingClockEdge || _executingCpu && (_physicalReplyPending || _cpuPhysicalBusPending))
            throw new InvalidOperationException("Capture the CPU state at a completed instruction boundary; physical peripheral phases can be saved outside the active CPU frame.");
        SynchronizePeripherals();
        CompleteWatchdogCpuReset();
        if (_cpuTransition != CpuTransition.None)
            throw new InvalidOperationException("Save the state after the current CPU transition completes.");
        if (_watchdogCpuResetDue && _pendingBusReset == 0) throw new InvalidOperationException("Save the reset state after the current CPU transaction completes.");
        data.Clear();
        SaveClockState(data);
        BinaryPrimitives.WriteUInt32LittleEndian(data, Sh7095Constants.ContextSignature);
        Cpu.SaveContext(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2<CpuBus>.ContextSize));
        int offset = 140;
        _io.CopyTo(data[offset..]); offset += _io.Length;
        _cache.CopyTo(data[offset..]); offset += _cache.Length;
        _valid.CopyTo(data[offset..]); offset += _valid.Length;
        _lru.CopyTo(data[offset..]); offset += _lru.Length;
        foreach (uint tag in _tags) { BinaryPrimitives.WriteUInt32LittleEndian(data[offset..], tag); offset += 4; }
        Span<int> words = stackalloc int[9] {_ocra, _ocrb, _frtRemainder, _wdtRemainder, 0, _externalLevel, _externalVector, Dreq[0] ? 1 : 0, Dreq[1] ? 1 : 0 };
        foreach (int word in words) { BinaryPrimitives.WriteInt32LittleEndian(data[offset..], word); offset += 4; }
        SavePhysicalBusState(data);
        SaveDmaState(data);
        BinaryPrimitives.WriteUInt64LittleEndian(data[Sh7095Constants.DivisionStateOffset..], _divisionCompletesAt);
        BinaryPrimitives.WriteUInt32LittleEndian(data[(Sh7095Constants.DivisionStateOffset + 8)..], _divisionQuotient);
        BinaryPrimitives.WriteUInt32LittleEndian(data[(Sh7095Constants.DivisionStateOffset + 12)..], _divisionRemainder);
        data[Sh7095Constants.DivisionStateOffset + 16] = _divisionOverflow ? (byte)1 : (byte)0;
        data[Sh7095Constants.UbcStateOffset] = (byte)((_ubcSequenceMatched ? 1 : 0) | (_ubcPending ? 2 : 0));
        data[Sh7095Constants.UbcAfterOffset] = _ubcAfterInstruction;
        data[Sh7095Constants.ExternalIrlModeOffset] = _externalIrlInputs ? (byte)1 : (byte)0;
        data[Sh7095Constants.PowerStateOffset] = (byte)_powerState;
        BinaryPrimitives.WriteUInt64LittleEndian(data[Sh7095Constants.StandbyWakeOffset..], _standbyWakeDeadline);
        BinaryPrimitives.WriteUInt64LittleEndian(data[Sh7095Constants.StandbyNmiOffset..], _standbyNmiEligibleAt);
        data[Sh7095Constants.NmiInputOffset] = (byte)(_nmiInput ? 1 : 0);
        data[Sh7095Constants.NmiPendingOffset] = (byte)(_nmiPending ? 1 : 0);
        data[Sh7095Constants.DmaStatusReadOffset] = _dmaStatusRead;
        data[Sh7095Constants.DmaNextChannelOffset] = (byte)_nextDmaChannel;
        data[Sh7095Constants.RefreshCompareReadOffset] = (byte)((_refreshCompareRead ? 1 : 0) | (_refreshPending ? 2 : 0));
        data[Sh7095Constants.WatchdogOverflowReadOffset] = (byte)((_watchdogOverflowRead ? 1 : 0) | (_watchdogResetRead ? 2 : 0));
        data[Sh7095Constants.SignalPinsOffset] = (byte)((_timerClockInput ? 1 : 0) | (_timerCaptureInput ? 2 : 0) | (_timerOutputA ? 4 : 0) | (_timerOutputB ? 8 : 0));
        SaveSerialState(data);
        BinaryPrimitives.WriteUInt16LittleEndian(data[Sh7095Constants.RefreshRemainderOffset..], (ushort)_refreshRemainder);
        BinaryPrimitives.WriteUInt64LittleEndian(data[Sh7095Constants.WatchdogReleaseOffset..], _watchdogReleaseAt);
        BinaryPrimitives.WriteUInt64LittleEndian(data[Sh7095Constants.WatchdogInternalResetOffset..], _watchdogInternalResetUntil);
        BinaryPrimitives.WriteUInt64LittleEndian(data[offset..], Ticks); BinaryPrimitives.WriteUInt64LittleEndian(data[(offset + 8)..], _serialReady);
    }
}
