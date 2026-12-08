using System.Runtime.CompilerServices;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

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
        int distance = (_io[C.RefreshConstantRegister] - _io[C.RefreshCounterRegister]) & 255;
        return distance == 0 ? 256 : distance;
    }

    private void AdvanceRefreshTimer(int cycles)
    {
        byte control = _io[C.RefreshControlRegister];
        if ((control & C.RefreshClockMask) == 0) return;
        int shift = GetRefreshShift(control);
        int divisor = 1 << shift;
        long elapsed = (long)_refreshRemainder + cycles;
        int steps = (int)(elapsed >> shift);
        _refreshRemainder = (int)(elapsed & (divisor - 1));
        if (steps == 0) return;
        int distance = RefreshStepsUntilMatch();
        if (steps < distance)
        {
            _io[C.RefreshCounterRegister] = unchecked((byte)(_io[C.RefreshCounterRegister] + steps));
            return;
        }
        steps -= distance;
        int period = _io[C.RefreshConstantRegister];
        if (period == 0) period = 256;
        _io[C.RefreshCounterRegister] = steps < period ? (byte)steps : (byte)(steps % period);
        _io[C.RefreshControlRegister] |= C.RefreshCompareFlag;
        RequestMemoryRefresh();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ulong NextRefreshEvent(ulong next)
    {
        byte control = _io[C.RefreshControlRegister];
        if ((control & C.RefreshClockMask) == 0) return next;
        bool compareLatched = (control & C.RefreshCompareFlag) != 0;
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
        int remainder = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[C.RefreshRemainderOffset..]);
        byte control = data[140 + C.RefreshControlRegister];
        return (control & C.RefreshClockMask) == 0 ? remainder == 0 : remainder < (1 << GetRefreshShift(control));
    }

}
