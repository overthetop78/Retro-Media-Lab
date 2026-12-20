using System.Buffers.Binary;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public const int ContextSize = Sh7095Constants.ContextBytes;

    public static bool CanLoadContext(ReadOnlySpan<byte> data) => data.Length == ContextSize && BinaryPrimitives.ReadUInt32LittleEndian(data) == Sh7095Constants.ContextSignature
        && data[Sh7095Constants.DmaNextChannelOffset] <= 1 && data[Sh7095Constants.RefreshCompareReadOffset] <= 3 && data[Sh7095Constants.WatchdogOverflowReadOffset] <= 3
        && data[Sh7095Constants.NmiInputOffset] <= 1 && data[Sh7095Constants.NmiPendingOffset] <= 1 && (data[Sh7095Constants.DmaStatusReadOffset] & ~6) == 0
        && data[Sh7095Constants.ExternalIrlModeOffset] <= 1 && data[Sh7095Constants.UbcStateOffset] <= 3 && data[Sh7095Constants.UbcAfterOffset] <= 3
        && CanLoadDivisionState(data)
        && CanLoadDmaState(data)
        && CanLoadPhysicalBusState(data)
        && CanLoadPowerState(data)
        && CanLoadClockState(data)
        && CanLoadTimerState(data)
        && CanLoadRefreshState(data)
        && CanLoadSerialState(data)
        && global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2<CpuBus>.CanLoadContext(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2<CpuBus>.ContextSize));
    private static bool CanLoadDivisionState(ReadOnlySpan<byte> data)
    {
        ulong deadline = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.DivisionStateOffset..]);
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[6128..]);
        bool overflow = data[Sh7095Constants.DivisionStateOffset + 16] != 0;
        return data[Sh7095Constants.DivisionStateOffset + 16] <= 1 && (deadline == 0
            || deadline > ticks && deadline - ticks <= (overflow ? 6UL : 39UL));
    }

    private static bool IsValidDeadline(ulong deadline, ulong ticks) => deadline == 0 || deadline > ticks;

    private static bool CanLoadTimerState(ReadOnlySpan<byte> data)
    {
        int frtRemainder = BinaryPrimitives.ReadInt32LittleEndian(data[6100..]);
        int frtSelect = data[140 + 0x16] & 3;
        int frtDivisor = frtSelect == 0 ? 8 : frtSelect == 1 ? 32 : 128;
        if ((uint)frtRemainder >= (uint)frtDivisor) return false;
        int watchdogRemainder = BinaryPrimitives.ReadInt32LittleEndian(data[6104..]);
        if ((uint)watchdogRemainder >= (1u << GetWatchdogShift(data[140 + Sh7095Constants.WatchdogControlRegister]))) return false;
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[6128..]);
        ulong pulse = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.WatchdogReleaseOffset..]);
        if (!IsValidDeadline(pulse, ticks) || pulse != 0 && pulse - ticks > Sh7095Constants.WatchdogOutputPulseCycles) return false;
        ulong reset = BinaryPrimitives.ReadUInt64LittleEndian(data[Sh7095Constants.WatchdogInternalResetOffset..]);
        if (!IsValidDeadline(reset, ticks)) return false;
        if (reset != 0)
        {
            if (reset - ticks > Sh7095Constants.WatchdogInternalResetCycles || data[140 + Sh7095Constants.WatchdogControlRegister] != 0x18
                || (data[140 + Sh7095Constants.WatchdogResetControlRegister] & 0xc0) != 0xc0) return false;
            ulong remaining = reset - ticks;
            if (remaining > Sh7095Constants.WatchdogInternalResetCycles - Sh7095Constants.WatchdogOutputPulseCycles)
                return pulse != 0 && pulse == reset - (Sh7095Constants.WatchdogInternalResetCycles - Sh7095Constants.WatchdogOutputPulseCycles);
            if (pulse != 0) return false;
        }
        return true;
    }

}
