using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void LoadContext(ReadOnlySpan<byte> data)
    {
        if (!CanLoadContext(data) || data[Sh7095Constants.ClockStateOffset] != (byte)_clockMode
            || (data[Sh7095Constants.PhysicalBusOffset + 77] != 0) != (_physicalBus is not null)) throw new ArgumentException(nameof(data));
        _signalGeneration++;
        _fallingClockEdge = false;
        _watchdogResetGeneration = 0; _watchdogCpuResetDue = false;
        ResetCodeTracking();
        Array.Clear(_codeVersions);
        _fetchMapVersion++;
        RequestCpuRestore(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2<CpuBus>.ContextSize)); int offset = 140;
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
        _divisionCompletesAt = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.DivisionStateOffset..]);
        _divisionQuotient = BinaryPrimitives.ReadUInt32LittleEndian(data[(Sh7095Constants.DivisionStateOffset + 8)..]);
        _divisionRemainder = BinaryPrimitives.ReadUInt32LittleEndian(data[(Sh7095Constants.DivisionStateOffset + 12)..]);
        _divisionOverflow = data[Sh7095Constants.DivisionStateOffset + 16] != 0;
        _ubcSequenceMatched = (data[Sh7095Constants.UbcStateOffset] & 1) != 0; _ubcPending = (data[Sh7095Constants.UbcStateOffset] & 2) != 0;
        _ubcAfterInstruction = data[Sh7095Constants.UbcAfterOffset];
        _externalIrlInputs = data[Sh7095Constants.ExternalIrlModeOffset] != 0; _resolvedExternalInterrupt = false;
        _powerState = (Enums.Sh7095PowerState)data[Sh7095Constants.PowerStateOffset];
        _standbyWakeDeadline = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.StandbyWakeOffset..]);
        _standbyNmiEligibleAt = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.StandbyNmiOffset..]);
        _nextDmaChannel = data[Sh7095Constants.DmaNextChannelOffset];
        _nmiInput = data[Sh7095Constants.NmiInputOffset] != 0;
        _nmiPending = data[Sh7095Constants.NmiPendingOffset] != 0;
        _dmaStatusRead = data[Sh7095Constants.DmaStatusReadOffset];
        _refreshCompareRead = (data[Sh7095Constants.RefreshCompareReadOffset] & 1) != 0;
        _refreshPending = (data[Sh7095Constants.RefreshCompareReadOffset] & 2) != 0;
        _watchdogOverflowRead = (data[Sh7095Constants.WatchdogOverflowReadOffset] & 1) != 0;
        _watchdogResetRead = (data[Sh7095Constants.WatchdogOverflowReadOffset] & 2) != 0;
        byte pins = data[Sh7095Constants.SignalPinsOffset];
        _timerClockInput = (pins & 1) != 0; _timerCaptureInput = (pins & 2) != 0;
        _timerOutputA = (pins & 4) != 0; _timerOutputB = (pins & 8) != 0;
        _watchdogReleaseAt = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.WatchdogReleaseOffset..]);
        _watchdogInternalResetUntil = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.WatchdogInternalResetOffset..]);
        LoadSerialState(data);
        LoadClockState(data);
        _refreshRemainder = BinaryPrimitives.ReadUInt16LittleEndian(data[Sh7095Constants.RefreshRemainderOffset..]);
        UpdateInterrupt(); SchedulePeripheralEvent(); if (!_executingCpu) Cpu.SynchronizeBusClock();
    }
}
