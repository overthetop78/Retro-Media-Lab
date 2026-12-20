using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Sh7095DmaTransaction _dmaTransaction;
    private byte _dmaTransferEndRead;

    private void SaveDmaState(Span<byte> context)
    {
        Span<byte> data = context.Slice(Sh7095Constants.DmaTransactionOffset, Sh7095Constants.DmaTransactionBytes);
        ref var t = ref _dmaTransaction;
        data[0] = (byte)t.Phase; data[1] = t.Channel; data[2] = t.Size;
        data[3] = t.WordsRead; data[4] = t.WordsWritten; data[5] = _dmaTransferEndRead; data[6] = (byte)_dmaAccess; data[7] = _dmaBurstOwned ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt32LittleEndian(data[8..], t.Source);
        BinaryPrimitives.WriteUInt32LittleEndian(data[12..], t.Destination);
        BinaryPrimitives.WriteUInt32LittleEndian(data[16..], t.Remaining);
        BinaryPrimitives.WriteUInt32LittleEndian(data[20..], t.Control);
        BinaryPrimitives.WriteUInt32LittleEndian(data[24..], t.Data0);
        BinaryPrimitives.WriteUInt32LittleEndian(data[28..], t.Data1);
        BinaryPrimitives.WriteUInt32LittleEndian(data[32..], t.Data2);
        BinaryPrimitives.WriteUInt32LittleEndian(data[36..], t.Data3);
        BinaryPrimitives.WriteUInt64LittleEndian(data[40..], t.NextEvent);
        data[48] = _dmaCycleStealPriority ? (byte)1 : (byte)0;
        data[49] = _dackChannel; data[50] = _dackActiveHigh ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt64LittleEndian(data[52..], _dackReleaseAt);
        data[60] = _dackSdramTail ? (byte)1 : (byte)0;
        data[61] = _dreqEdgePending; data[62] = _dreqEdgeBurst;
    }

    private void LoadDmaState(ReadOnlySpan<byte> context)
    {
        ReadOnlySpan<byte> data = context.Slice(Sh7095Constants.DmaTransactionOffset, Sh7095Constants.DmaTransactionBytes);
        ref var t = ref _dmaTransaction;
        t.Phase = (Sh7095DmaPhase)data[0]; t.Channel = data[1]; t.Size = data[2];
        t.WordsRead = data[3]; t.WordsWritten = data[4]; _dmaTransferEndRead = data[5]; _dmaAccess = (Sh7095DmaAccess)data[6]; _dmaBurstOwned = data[7] != 0;
        t.Source = BinaryPrimitives.ReadUInt32LittleEndian(data[8..]);
        t.Destination = BinaryPrimitives.ReadUInt32LittleEndian(data[12..]);
        t.Remaining = BinaryPrimitives.ReadUInt32LittleEndian(data[16..]);
        t.Control = BinaryPrimitives.ReadUInt32LittleEndian(data[20..]);
        t.Data0 = BinaryPrimitives.ReadUInt32LittleEndian(data[24..]); t.Data1 = BinaryPrimitives.ReadUInt32LittleEndian(data[28..]);
        t.Data2 = BinaryPrimitives.ReadUInt32LittleEndian(data[32..]); t.Data3 = BinaryPrimitives.ReadUInt32LittleEndian(data[36..]);
        t.NextEvent = BinaryPrimitives.ReadUInt64LittleEndian(data[40..]);
        _dmaCycleStealPriority = data[48] != 0;
        _dackChannel = data[49]; _dackActiveHigh = data[50] != 0;
        _dackReleaseAt = BinaryPrimitives.ReadUInt64LittleEndian(data[52..]);
        _dackSdramTail = data[60] != 0;
        _dreqEdgePending = data[61]; _dreqEdgeBurst = data[62];
    }

    private static bool CanLoadDmaState(ReadOnlySpan<byte> context)
    {
        ReadOnlySpan<byte> data = context.Slice(Sh7095Constants.DmaTransactionOffset, Sh7095Constants.DmaTransactionBytes);
        if (BinaryPrimitives.ReadInt32LittleEndian(context[6108..]) != 0) return false;
        if (data[0] > (byte)Sh7095DmaPhase.Writing || data[5] > 3 || data[6] > 2 || data[7] > 1 || data[48] > 1 || data[49] > 2 || data[50] > 1 || data[51] != 0 || data[60] > 1 || data[61] > 3 || data[62] > 3 || data[63] != 0) return false;
        ulong release = BinaryPrimitives.ReadUInt64LittleEndian(data[52..]);
        if (data[49] == 0 ? release != 0 || data[60] != 0 : release != 0 && release <= BinaryPrimitives.ReadUInt64LittleEndian(context[6128..])
            || data[49] != data[1] + 1 || data[6] != (byte)Sh7095DmaAccess.Physical) return false;
        if (data[0] == 0) return data[..5].IndexOfAnyExcept((byte)0) < 0 && data[6..48].IndexOfAnyExcept((byte)0) < 0;
        if (data[1] > 1 || data[2] is not (1 or 2 or 4 or 16)
            || data[3] > 4 || data[4] > 4 || data[4] > data[3]) return false;
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(data[16..]);
        uint control = BinaryPrimitives.ReadUInt32LittleEndian(data[20..]);
        int sizeCode = (int)(control >> 10 & 3);
        if (count is 0 or > 0x1000000 || (control & 0xffff0000) != 0 || data[2] != (sizeCode == 3 ? 16 : 1 << sizeCode)) return false;
        if (data[49] != 0)
        {
            ReadOnlySpan<byte> bus = context.Slice(Sh7095Constants.PhysicalBusOffset, Sh7095Constants.PhysicalBusStateBytes);
            var busType = (Sh7095BusCycleType)bus[2];
            if ((data[50] != 0) != ((control & 0x80) != 0)) return false;
            if (release != 0)
            {
                if (bus[0] != (byte)Sh7095BscPhase.Transferring
                    || release != BinaryPrimitives.ReadUInt64LittleEndian(bus[56..])) return false;
            }
            else if (data[60] == 0 && bus[0] is not ((byte)Sh7095BscPhase.Precharge or (byte)Sh7095BscPhase.Activating)) return false;
            if (data[60] != 0)
            {
                if ((control & 0x108) != 0 || data[2] == 16) return false;
                if (busType == Sh7095BusCycleType.DmaRead)
                {
                    if (bus[1] != (byte)Sh7095BscMemory.Sdram
                        || bus[0] is not ((byte)Sh7095BscPhase.Discarding or (byte)Sh7095BscPhase.Idle)) return false;
                }
                else if (busType != Sh7095BusCycleType.DmaWrite) return false;
            }
            else if (busType is not (Sh7095BusCycleType.DmaSingleRead or Sh7095BusCycleType.DmaSingleWrite)
                && busType != ((control & 0x100) != 0 ? Sh7095BusCycleType.DmaWrite : Sh7095BusCycleType.DmaRead)) return false;
        }
        bool single = (control & 8) != 0;
        if (single && (data[2] == 16 || (control & 0x200) != 0 || context[Sh7095Constants.PhysicalBusOffset + 77] == 0
            || (context[140 + 0x71 + data[1]] & 3) != 0)) return false;
        ulong next = BinaryPrimitives.ReadUInt64LittleEndian(data[40..]);
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(context[6128..]);
        if (data[0] == (byte)Sh7095DmaPhase.AwaitingBus) return data[6] == 0 && data[3] == 0 && data[4] == 0;
        bool reading = data[0] == (byte)Sh7095DmaPhase.Reading;
        int words = data[2] == 16 ? 4 : 1;
        if (reading ? data[4] != 0 || data[3] >= words : data[3] != words || data[4] >= words) return false;
        if (single && data[6] != (byte)Sh7095DmaAccess.Physical) return false;
        if (data[6] == (byte)Sh7095DmaAccess.Internal)
        {
            uint address = BinaryPrimitives.ReadUInt32LittleEndian(data[(reading ? 8 : 12)..]);
            if (reading && data[2] == 16) address = unchecked(address + (uint)data[3] * 4);
            if (!IsInternalDmaAddress(address)) return false;
            if (next <= ticks) return false;
            if (address is >= 0xffffff00 and < 0xffffff20)
            {
                ulong divisionDeadline = BinaryPrimitives.ReadUInt64LittleEndian(context[Sh7095Constants.DivisionStateOffset..]);
                return next - ticks <= 1 || (divisionDeadline != 0 && next == divisionDeadline);
            }
            return next - ticks <= 1;
        }
        if (data[6] == (byte)Sh7095DmaAccess.Logical)
            return context[Sh7095Constants.PhysicalBusOffset + 77] == 0 && next > ticks && next - ticks <= (ulong)int.MaxValue + 1;
        if (reading && data[3] != 0) return false;
        if (context[Sh7095Constants.PhysicalBusOffset + 77] == 0 || next != ulong.MaxValue) return false;
        var type = (Sh7095BusCycleType)context[Sh7095Constants.PhysicalBusOffset + 2];
        if (single) return data[0] == (byte)Sh7095DmaPhase.Writing && type == ((control & 0x100) != 0
            ? Sh7095BusCycleType.DmaSingleWrite : Sh7095BusCycleType.DmaSingleRead);
        return data[0] == (byte)Sh7095DmaPhase.Reading ? type == Sh7095BusCycleType.DmaRead
            : type == Sh7095BusCycleType.DmaWrite;
    }
}
