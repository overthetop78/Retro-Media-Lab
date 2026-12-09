using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void LoadContext(ReadOnlySpan<byte> data)
    {
        if (!CanLoadContext(data) || data[C.ClockStateOffset] != (byte)_clockMode
            || (data[C.PhysicalBusOffset + 77] != 0) != (_physicalBus is not null)) throw new ArgumentException(nameof(data));
        _signalGeneration++;
        _fallingClockEdge = false;
        _watchdogResetGeneration = 0; _watchdogCpuResetDue = false;
        ResetCodeTracking();
        Array.Clear(_codeVersions);
        _fetchMapVersion++;
        RequestCpuRestore(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.ContextSize)); int offset = 140;
        data.Slice(offset, _io.Length).CopyTo(_io); offset += _io.Length;
        RefreshUbcEnabled();
        data.Slice(offset, _cache.Length).CopyTo(_cache); offset += _cache.Length;
        data.Slice(offset, _valid.Length).CopyTo(_valid); offset += _valid.Length;
        data.Slice(offset, _lru.Length).CopyTo(_lru); offset += _lru.Length;
        for (int i = 0; i < _tags.Length; i++) { _tags[i] = BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]); offset += 4; }
        Span<int> words = stackalloc int[9]; for (int i = 0; i < words.Length; i++) { words[i] = BinaryPrimitives.ReadInt32LittleEndian(data[offset..]); offset += 4; }
        _ocra = (ushort)words[0]; _ocrb = (ushort)words[1]; _frtRemainder = words[2]; _wdtRemainder = words[3];
        _externalLevel = words[5]; _externalVector = words[6]; _dreq[0] = words[7] != 0; _dreq[1] = words[8] != 0;
        Ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]); _serialReady = BinaryPrimitives.ReadUInt64LittleEndian(data[(offset + 8)..]); _peripheralTicks = Ticks;
        LoadPhysicalBusState(data);
        LoadDmaState(data);
        _divisionCompletesAt = BinaryPrimitives.ReadUInt64LittleEndian(data[C.DivisionStateOffset..]);
        _divisionQuotient = BinaryPrimitives.ReadUInt32LittleEndian(data[(C.DivisionStateOffset + 8)..]);
        _divisionRemainder = BinaryPrimitives.ReadUInt32LittleEndian(data[(C.DivisionStateOffset + 12)..]);
        _divisionOverflow = data[C.DivisionStateOffset + 16] != 0;
        _ubcSequenceMatched = (data[C.UbcStateOffset] & 1) != 0; _ubcPending = (data[C.UbcStateOffset] & 2) != 0;
        _ubcAfterInstruction = data[C.UbcAfterOffset];
        _externalIrlInputs = data[C.ExternalIrlModeOffset] != 0; _resolvedExternalInterrupt = false;
        _powerState = (Enums.Sh7095PowerState)data[C.PowerStateOffset];
        _standbyWakeDeadline = BinaryPrimitives.ReadUInt64LittleEndian(data[C.StandbyWakeOffset..]);
        _standbyNmiEligibleAt = BinaryPrimitives.ReadUInt64LittleEndian(data[C.StandbyNmiOffset..]);
        _nextDmaChannel = data[C.DmaNextChannelOffset];
        _nmiInput = data[C.NmiInputOffset] != 0;
        _nmiPending = data[C.NmiPendingOffset] != 0;
        _dmaStatusRead = data[C.DmaStatusReadOffset];
        _refreshCompareRead = (data[C.RefreshCompareReadOffset] & 1) != 0;
        _refreshPending = (data[C.RefreshCompareReadOffset] & 2) != 0;
        _watchdogOverflowRead = (data[C.WatchdogOverflowReadOffset] & 1) != 0;
        _watchdogResetRead = (data[C.WatchdogOverflowReadOffset] & 2) != 0;
        byte pins = data[C.SignalPinsOffset];
        _timerClockInput = (pins & 1) != 0; _timerCaptureInput = (pins & 2) != 0;
        _timerOutputA = (pins & 4) != 0; _timerOutputB = (pins & 8) != 0;
        _watchdogReleaseAt = BinaryPrimitives.ReadUInt64LittleEndian(data[C.WatchdogReleaseOffset..]);
        _watchdogInternalResetUntil = BinaryPrimitives.ReadUInt64LittleEndian(data[C.WatchdogInternalResetOffset..]);
        LoadSerialState(data);
        LoadClockState(data);
        _refreshRemainder = BinaryPrimitives.ReadUInt16LittleEndian(data[C.RefreshRemainderOffset..]);
        UpdateInterrupt(); SchedulePeripheralEvent(); if (!_executingCpu) Cpu.SynchronizeBusClock();
    }
}
