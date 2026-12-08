using System.Buffers.Binary;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public const int ContextSize = C.ContextBytes;

    public static bool CanLoadContext(ReadOnlySpan<byte> data) => data.Length == ContextSize && BinaryPrimitives.ReadUInt32LittleEndian(data) == C.ContextSignature
        && data[C.DmaNextChannelOffset] <= 1 && data[C.RefreshCompareReadOffset] <= 3 && data[C.WatchdogOverflowReadOffset] <= 3
        && data[C.NmiInputOffset] <= 1 && data[C.NmiPendingOffset] <= 1 && (data[C.DmaStatusReadOffset] & ~6) == 0
        && data[C.ExternalIrlModeOffset] <= 1 && data[C.UbcStateOffset] <= 3 && data[C.UbcAfterOffset] <= 3
        && CanLoadDivisionState(data)
        && CanLoadDmaState(data)
        && CanLoadPhysicalBusState(data)
        && CanLoadPowerState(data)
        && CanLoadTimerState(data)
        && CanLoadRefreshState(data)
        && CanLoadSerialState(data)
        && global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.CanLoadContext(data.Slice(4, global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2<CpuBus>.ContextSize));
    private static bool CanLoadDivisionState(ReadOnlySpan<byte> data)
    {
        ulong deadline = BinaryPrimitives.ReadUInt64LittleEndian(data[C.DivisionStateOffset..]);
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[6128..]);
        bool overflow = data[C.DivisionStateOffset + 16] != 0;
        return data[C.DivisionStateOffset + 16] <= 1 && (deadline == 0
            || deadline > ticks && deadline - ticks <= (overflow ? 6UL : 39UL)
            || data[C.PowerStateOffset] >= 2 && deadline <= ticks);
    }

    private static bool IsValidDeadline(ulong deadline, ulong ticks) => deadline == 0 || deadline > ticks;

    private static bool CanLoadTimerState(ReadOnlySpan<byte> data)
    {
        int frtRemainder = BinaryPrimitives.ReadInt32LittleEndian(data[6100..]);
        int frtSelect = data[140 + 0x16] & 3;
        int frtDivisor = frtSelect == 0 ? 8 : frtSelect == 1 ? 32 : 128;
        if ((uint)frtRemainder >= (uint)frtDivisor) return false;
        int watchdogRemainder = BinaryPrimitives.ReadInt32LittleEndian(data[6104..]);
        if ((uint)watchdogRemainder >= (1u << GetWatchdogShift(data[140 + C.WatchdogControlRegister]))) return false;
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[6128..]);
        ulong pulse = BinaryPrimitives.ReadUInt64LittleEndian(data[C.WatchdogReleaseOffset..]);
        if (!IsValidDeadline(pulse, ticks) || pulse != 0 && pulse - ticks > C.WatchdogOutputPulseCycles) return false;
        ulong reset = BinaryPrimitives.ReadUInt64LittleEndian(data[C.WatchdogInternalResetOffset..]);
        if (!IsValidDeadline(reset, ticks)) return false;
        if (reset != 0)
        {
            if (reset - ticks > C.WatchdogInternalResetCycles || data[140 + C.WatchdogControlRegister] != 0x18
                || (data[140 + C.WatchdogResetControlRegister] & 0xc0) != 0xc0) return false;
            ulong remaining = reset - ticks;
            if (remaining > C.WatchdogInternalResetCycles - C.WatchdogOutputPulseCycles)
                return pulse != 0 && pulse == reset - (C.WatchdogInternalResetCycles - C.WatchdogOutputPulseCycles);
            if (pulse != 0) return false;
        }
        return true;
    }

}
