using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SavePhysicalBusState(Span<byte> context)
    {
        Span<byte> data = context.Slice(Sh7095Constants.PhysicalBusOffset, Sh7095Constants.PhysicalBusStateBytes);
        ref var t = ref _busTransaction;
        data[0] = (byte)t.Phase; data[1] = (byte)t.Memory; data[2] = (byte)t.Type;
        data[3] = t.Area; data[4] = t.Width; data[5] = t.Length; data[6] = t.Completed; data[7] = t.BeatBytes;
        data[8] = t.ByteEnable; data[9] = (byte)((t.Write ? 1 : 0) | (t.LittleEndian ? 2 : 0));
        BinaryPrimitives.WriteUInt16LittleEndian(data[10..], t.Bcr1);
        BinaryPrimitives.WriteUInt16LittleEndian(data[12..], t.Wcr);
        BinaryPrimitives.WriteUInt16LittleEndian(data[14..], t.Mcr);
        BinaryPrimitives.WriteUInt32LittleEndian(data[16..], t.Address);
        BinaryPrimitives.WriteUInt32LittleEndian(data[20..], t.Data0);
        BinaryPrimitives.WriteUInt32LittleEndian(data[24..], t.Data1);
        BinaryPrimitives.WriteUInt32LittleEndian(data[28..], t.Data2);
        BinaryPrimitives.WriteUInt32LittleEndian(data[32..], t.Data3);
        BinaryPrimitives.WriteUInt32LittleEndian(data[36..], t.BeatData);
        BinaryPrimitives.WriteUInt64LittleEndian(data[40..], t.StartedAt);
        BinaryPrimitives.WriteUInt64LittleEndian(data[48..], t.BeatStartedAt);
        BinaryPrimitives.WriteUInt64LittleEndian(data[56..], t.NextEvent);
        BinaryPrimitives.WriteUInt64LittleEndian(data[64..], _previousBusEnd);
        BinaryPrimitives.WriteInt32LittleEndian(data[72..], _previousBusArea);
        data[76] = _previousBusWrite ? (byte)1 : (byte)0;
        data[77] = _physicalBus is null ? (byte)0 : (byte)1;
        data[78] = t.Bank; data[79] = _physicalReplyPending ? (byte)1 : (byte)0;
        data[179] = t.Aborted ? (byte)1 : (byte)0;
        data[177] = _pendingBusReset; data[178] = _watchdogCpuResetDue && _pendingBusReset != 0 ? (byte)1 : (byte)0;
        data[94] = t.CommandAreas; data[95] = _selfRefreshAreas; data[176] = t.CommandStarted ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt32LittleEndian(data[80..], _dramRow);
        BinaryPrimitives.WriteUInt64LittleEndian(data[84..], _dramReady);
        data[92] = _dramOpen ? (byte)1 : (byte)0; data[93] = _sdramOpen;
        for (int i = 0; i < 4; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(data[(96 + 4 * i)..], _sdramRows[i]);
            BinaryPrimitives.WriteUInt64LittleEndian(data[(112 + 8 * i)..], _sdramReady[i]);
            BinaryPrimitives.WriteUInt64LittleEndian(data[(144 + 8 * i)..], _sdramPrechargeAfter[i]);
        }
    }

    private void LoadPhysicalBusState(ReadOnlySpan<byte> context)
    {
        ReadOnlySpan<byte> data = context.Slice(Sh7095Constants.PhysicalBusOffset, Sh7095Constants.PhysicalBusStateBytes);
        ref var t = ref _busTransaction;
        t.Phase = (Sh7095BscPhase)data[0]; t.Memory = (Sh7095BscMemory)data[1]; t.Type = (Sh7095BusCycleType)data[2];
        t.Area = data[3]; t.Width = data[4]; t.Length = data[5]; t.Completed = data[6]; t.BeatBytes = data[7];
        t.ByteEnable = data[8]; t.Write = (data[9] & 1) != 0; t.LittleEndian = (data[9] & 2) != 0;
        t.Bcr1 = BinaryPrimitives.ReadUInt16LittleEndian(data[10..]);
        t.Wcr = BinaryPrimitives.ReadUInt16LittleEndian(data[12..]);
        t.Mcr = BinaryPrimitives.ReadUInt16LittleEndian(data[14..]);
        t.Address = BinaryPrimitives.ReadUInt32LittleEndian(data[16..]);
        t.Data0 = BinaryPrimitives.ReadUInt32LittleEndian(data[20..]); t.Data1 = BinaryPrimitives.ReadUInt32LittleEndian(data[24..]);
        t.Data2 = BinaryPrimitives.ReadUInt32LittleEndian(data[28..]); t.Data3 = BinaryPrimitives.ReadUInt32LittleEndian(data[32..]);
        t.BeatData = BinaryPrimitives.ReadUInt32LittleEndian(data[36..]);
        t.StartedAt = BinaryPrimitives.ReadUInt64LittleEndian(data[40..]); t.BeatStartedAt = BinaryPrimitives.ReadUInt64LittleEndian(data[48..]);
        t.NextEvent = BinaryPrimitives.ReadUInt64LittleEndian(data[56..]);
        _previousBusEnd = BinaryPrimitives.ReadUInt64LittleEndian(data[64..]);
        _previousBusArea = BinaryPrimitives.ReadInt32LittleEndian(data[72..]); _previousBusWrite = data[76] != 0;
        t.Bank = data[78]; _physicalReplyPending = data[79] != 0;
        t.Aborted = data[179] != 0;
        _pendingBusReset = data[177]; _watchdogCpuResetDue = data[178] != 0;
        if (_watchdogCpuResetDue) _watchdogCpuResetType = Sh7095ResetType.Manual;
        t.CommandAreas = data[94]; _selfRefreshAreas = data[95]; t.CommandStarted = data[176] != 0;
        _dramRow = BinaryPrimitives.ReadUInt32LittleEndian(data[80..]);
        _dramReady = BinaryPrimitives.ReadUInt64LittleEndian(data[84..]);
        _dramOpen = data[92] != 0; _sdramOpen = data[93];
        for (int i = 0; i < 4; i++)
        {
            _sdramRows[i] = BinaryPrimitives.ReadUInt32LittleEndian(data[(96 + 4 * i)..]);
            _sdramReady[i] = BinaryPrimitives.ReadUInt64LittleEndian(data[(112 + 8 * i)..]);
            _sdramPrechargeAfter[i] = BinaryPrimitives.ReadUInt64LittleEndian(data[(144 + 8 * i)..]);
        }
        _resumePhysicalTransfer = _physicalReplyPending;
    }

    private static bool CanLoadPhysicalBusState(ReadOnlySpan<byte> context)
    {
        ReadOnlySpan<byte> data = context.Slice(Sh7095Constants.PhysicalBusOffset, Sh7095Constants.PhysicalBusStateBytes);
        if (data[0] > (byte)Sh7095BscPhase.CommandPrecharge || data[1] > (byte)Sh7095BscMemory.PseudoSram
            || data[2] > (byte)Sh7095BusCycleType.DmaSingleWrite || data[3] > 3 || (data[9] & ~3) != 0
            || data[76] > 1 || data[77] > 1 || data[78] > 3 || data[92] > 1 || data[93] > 15 || data[79] > 1 || (data[95] & ~12) != 0 || data[176] > 1 || data[177] > 2 || data[178] > 1 || data[179] > 1) return false;
        if (data[179] != 0 && (data[2] is not ((byte)Sh7095BusCycleType.DmaRead or (byte)Sh7095BusCycleType.DmaWrite or (byte)Sh7095BusCycleType.DmaSingleRead or (byte)Sh7095BusCycleType.DmaSingleWrite)
            || data[0] is not ((byte)Sh7095BscPhase.Idle or (byte)Sh7095BscPhase.Discarding))) return false;
        int previous = BinaryPrimitives.ReadInt32LittleEndian(data[72..]);
        if (previous is < -1 or > 3) return false;
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(context[6128..]);
        if (BinaryPrimitives.ReadUInt64LittleEndian(data[64..]) > ticks) return false;
        // Largest possible recovery is bounded by an eight-beat burst plus MCR precharge/write/refresh holds.
        static bool RecoveryInRange(ulong deadline, ulong now) => deadline <= now || deadline - now <= 8 + 2 + 2 + 4;
        if (!RecoveryInRange(BinaryPrimitives.ReadUInt64LittleEndian(data[84..]), ticks)
            || BinaryPrimitives.ReadUInt32LittleEndian(data[80..]) > 0x7fffff) return false;
        for (int i = 0; i < 4; i++)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(data[(96 + 4 * i)..]) > 0x7ff
                || !RecoveryInRange(BinaryPrimitives.ReadUInt64LittleEndian(data[(112 + 8 * i)..]), ticks)
                || !RecoveryInRange(BinaryPrimitives.ReadUInt64LittleEndian(data[(144 + 8 * i)..]), ticks)) return false;
        }
        if (data[77] == 0 && data.Slice(78, 102).IndexOfAnyExcept((byte)0) >= 0) return false;
        if (data[178] != 0 && (data[177] == 0 || BinaryPrimitives.ReadUInt64LittleEndian(context[Sh7095Constants.WatchdogInternalResetOffset..]) != 0)) return false;
        if (data[177] != 0 && data[0] is (byte)Sh7095BscPhase.Idle or (byte)Sh7095BscPhase.AwaitingBus) return false;
        if (data[0] == 0) return true;
        ulong next = BinaryPrimitives.ReadUInt64LittleEndian(data[56..]);
        if (next < ticks || BinaryPrimitives.ReadUInt64LittleEndian(data[40..]) > ticks || BinaryPrimitives.ReadUInt64LittleEndian(data[48..]) > ticks) return false;
        if (IsMemoryCommand((Sh7095BusCycleType)data[2]))
        {
            if (data[77] == 0 || data[94] is not (4 or 8 or 12) || data[5] != 0 || data[6] != 0
                || data[4] is not (2 or 4) || data[9] != 0 || data[3] != ((data[94] & 4) != 0 ? 2 : 3)
                || data[0] is not ((byte)Sh7095BscPhase.AwaitingBus or (byte)Sh7095BscPhase.Precharge
                    or (byte)Sh7095BscPhase.CommandPrecharge or (byte)Sh7095BscPhase.Refreshing or (byte)Sh7095BscPhase.Completing)) return false;
            ushort commandBcr1 = BinaryPrimitives.ReadUInt16LittleEndian(data[10..]);
            ushort commandMcr = BinaryPrimitives.ReadUInt16LittleEndian(data[14..]);
            var commandMemory = (Sh7095BscMemory)data[1];
            if (commandMemory is not (Sh7095BscMemory.Sdram or Sh7095BscMemory.Dram or Sh7095BscMemory.PseudoSram)
                || commandMemory != DecodeBusMemory(data[3], commandBcr1)
                || data[4] != ((commandMcr & 0x40) != 0 ? 4 : 2)) return false;
            if (data[2] == (byte)Sh7095BusCycleType.SdramModeSet)
                return commandMemory == Sh7095BscMemory.Sdram && data[0] != (byte)Sh7095BscPhase.Completing
                    && BinaryPrimitives.ReadUInt32LittleEndian(data[16..]) < 0x4000 && (data[16] & 1) == 0;
            return data[2] == (byte)Sh7095BusCycleType.Refresh || commandMemory != Sh7095BscMemory.Dram;
        }
        if (data[0] > (byte)Sh7095BscPhase.Discarding || data[77] == 0 || data[4] is not (1 or 2 or 4) || data[5] is not (1 or 2 or 4 or 16)
            || data[6] > data[5] || data[7] > data[4] || data[8] >= (1 << data[4])) return false;
        uint address = BinaryPrimitives.ReadUInt32LittleEndian(data[16..]);
        if (address >= 0x08000000 || (address >> 25) != data[3]) return false;
        if (data[2] is (byte)Sh7095BusCycleType.DmaSingleRead or (byte)Sh7095BusCycleType.DmaSingleWrite
            && (data[5] == 16 || data[1] == (byte)Sh7095BscMemory.Sdram)) return false;
        if (data[1] == (byte)Sh7095BscMemory.Sdram && data[0] >= (byte)Sh7095BscPhase.Activating
            && (data[3] < 2 || data[78] / 2 != data[3] - 2)) return false;
        bool discarded = data[0] == (byte)Sh7095BscPhase.Discarding;
        if (discarded ? (data[179] == 0 ? data[6] != data[5] : data[6] > data[5]) || data[1] != (byte)Sh7095BscMemory.Sdram || (data[9] & 1) != 0 : data[6] == data[5]) return false;
        bool write = data[2] is (byte)Sh7095BusCycleType.DataWrite or (byte)Sh7095BusCycleType.DmaWrite or (byte)Sh7095BusCycleType.DmaSingleWrite;
        if (write != ((data[9] & 1) != 0) || write && data[5] == 16) return false;
        ushort bcr1 = BinaryPrimitives.ReadUInt16LittleEndian(data[10..]);
        if (data[3] >= 2 && (bcr1 & 7) >= 6 || (byte)DecodeBusMemory(data[3], bcr1) != data[1]) return false;
        if (data[0] == (byte)Sh7095BscPhase.Transferring)
        {
            int lane = (int)((address + data[6]) & (uint)(data[4] - 1));
            int bytes = Math.Min(data[5] - data[6], data[4] - lane);
            if (data[7] != bytes || data[8] != (((1 << bytes) - 1) << lane)) return false;
        }
        if (BinaryPrimitives.ReadUInt64LittleEndian(data[40..]) > ticks || BinaryPrimitives.ReadUInt64LittleEndian(data[48..]) > ticks) return false;
        if (next < ticks || data[0] == (byte)Sh7095BscPhase.Transferring && (data[7] == 0 || data[8] == 0 || next == ulong.MaxValue)) return false;
        return true;
    }
}
