using System.Runtime.CompilerServices;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _refreshRemainder;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetRefreshShift(byte control) => ((control >> 3) & 7) switch
    {
        0 => 0, 1 => 2, 2 => 4, 3 => 6, 4 => 8, 5 => 10, 6 => 11, _ => 12
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int RefreshStepsUntilMatch()
    {
        int distance = (_io[Sh7095Constants.RefreshConstantRegister] - _io[Sh7095Constants.RefreshCounterRegister]) & 255;
        return distance == 0 ? 256 : distance;
    }

    private void AdvanceRefreshTimer(int cycles)
    {
        byte control = _io[Sh7095Constants.RefreshControlRegister];
        if ((control & Sh7095Constants.RefreshClockMask) == 0) return;
        int shift = GetRefreshShift(control);
        int divisor = 1 << shift;
        long elapsed = (long)_refreshRemainder + cycles;
        int steps = (int)(elapsed >> shift);
        _refreshRemainder = (int)(elapsed & (divisor - 1));
        if (steps == 0) return;
        int distance = RefreshStepsUntilMatch();
        if (steps < distance)
        {
            _io[Sh7095Constants.RefreshCounterRegister] = unchecked((byte)(_io[Sh7095Constants.RefreshCounterRegister] + steps));
            return;
        }
        steps -= distance;
        int period = _io[Sh7095Constants.RefreshConstantRegister];
        if (period == 0) period = 256;
        _io[Sh7095Constants.RefreshCounterRegister] = steps < period ? (byte)steps : (byte)(steps % period);
        _io[Sh7095Constants.RefreshControlRegister] |= Sh7095Constants.RefreshCompareFlag;
        RequestMemoryRefresh();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ulong NextRefreshEvent(ulong next)
    {
        byte control = _io[Sh7095Constants.RefreshControlRegister];
        if ((control & Sh7095Constants.RefreshClockMask) == 0) return next;
        bool compareLatched = (control & Sh7095Constants.RefreshCompareFlag) != 0;
        bool noPhysicalEffect = _physicalBus is null
            ? _refreshPending || !AutomaticRefreshEnabled : !_refreshPending && !AutomaticRefreshEnabled;
        if (compareLatched && noPhysicalEffect)
        {
            // No new flag or physical refresh can be produced. Keep elapsed arithmetic bounded;
            // RTCNT and the divider phase are materialized by the next synchronization.
            return Math.Min(next, Ticks + int.MaxValue);
        }
        int shift = GetRefreshShift(control);
        ulong deadline = Ticks + (ulong)((RefreshStepsUntilMatch() << shift) - _refreshRemainder);
        return Math.Min(next, deadline);
    }
    private static bool CanLoadRefreshState(ReadOnlySpan<byte> data)
    {
        int remainder = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[Sh7095Constants.RefreshRemainderOffset..]);
        byte control = data[140 + Sh7095Constants.RefreshControlRegister];
        return (control & Sh7095Constants.RefreshClockMask) == 0 ? remainder == 0 : remainder < (1 << GetRefreshShift(control));
    }

}
