using System.Runtime.CompilerServices;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _refreshRemainder;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetRefreshDivisor(byte control) => ((control >> 3) & 7) switch
    {
        0 => 0, 1 => 4, 2 => 16, 3 => 64, 4 => 256, 5 => 1024, 6 => 2048, _ => 4096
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
        int divisor = GetRefreshDivisor(control);
        long elapsed = (long)_refreshRemainder + cycles;
        int steps = (int)(elapsed / divisor);
        _refreshRemainder = (int)(elapsed % divisor);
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
        _io[C.RefreshCounterRegister] = (byte)(steps % period);
        _io[C.RefreshControlRegister] |= C.RefreshCompareFlag;
        RequestMemoryRefresh();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ulong NextRefreshEvent(ulong next)
    {
        byte control = _io[C.RefreshControlRegister];
        if ((control & C.RefreshClockMask) == 0) return next;
        int divisor = GetRefreshDivisor(control);
        ulong deadline = Ticks + (ulong)(RefreshStepsUntilMatch() * divisor - _refreshRemainder);
        return Math.Min(next, deadline);
    }
    private static bool CanLoadRefreshState(ReadOnlySpan<byte> data)
    {
        int remainder = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[C.RefreshRemainderOffset..]);
        int divisor = GetRefreshDivisor(data[140 + C.RefreshControlRegister]);
        return divisor == 0 ? remainder == 0 : remainder < divisor;
    }

}
