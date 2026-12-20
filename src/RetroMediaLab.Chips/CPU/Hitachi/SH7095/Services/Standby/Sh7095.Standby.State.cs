using System.Buffers.Binary;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool CanLoadPowerState(ReadOnlySpan<byte> data)
    {
        byte state = data[Sh7095Constants.PowerStateOffset];
        if (state > 3 || (data[140 + 0x91] & 0x20) != 0) return false;
        ulong deadline = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.StandbyWakeOffset..]);
        ulong eligible = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.StandbyNmiOffset..]);
        if (state < 2) return deadline == 0 && eligible == 0;
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[6128..]);
        if (eligible > ticks && eligible - ticks > 2) return false;
        if (deadline == 0) return state == 2;
        if (state != 3) return false;
        int remainder = BinaryPrimitives.ReadInt32LittleEndian(data[6104..]);
        ulong remaining = (ulong)(((256 - data[140 + 0x81]) << GetWatchdogShift(data[140 + 0x80])) - remainder);
        return data[Sh7095Constants.NmiPendingOffset] != 0 && deadline == Math.Max(ticks, eligible) + remaining;
    }
}
