using System.Runtime.CompilerServices;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _refreshRemainder;

    private int RefreshDivisor => ((_io[C.RefreshControlRegister] >> 3) & 7) switch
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
        int divisor = RefreshDivisor;
        if (divisor == 0) return;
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
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ulong NextRefreshEvent(ulong next)
    {
        int divisor = RefreshDivisor;
        if (divisor == 0) return next;
        ulong deadline = Ticks + (ulong)(RefreshStepsUntilMatch() * divisor - _refreshRemainder);
        return Math.Min(next, deadline);
    }
    private static bool CanLoadRefreshState(ReadOnlySpan<byte> data)
    {
        int remainder = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[C.RefreshRemainderOffset..]);
        int divisor = ((data[140 + C.RefreshControlRegister] >> 3) & 7) switch
        {
            0 => 4096, 1 => 4, 2 => 16, 3 => 64, 4 => 256, 5 => 1024, 6 => 2048, _ => 4096
        };
        return remainder < divisor;
    }

}
