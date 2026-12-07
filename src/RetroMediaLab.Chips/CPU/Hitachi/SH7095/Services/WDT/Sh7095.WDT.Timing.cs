using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void AdvanceWatchdog(int cycles)
    {
        if ((_io[C.WatchdogControlRegister] & 0x20) != 0)
        {
            int divisor = 2 << ((_io[C.WatchdogControlRegister] & 7) * 2); _wdtRemainder += cycles;
            int count = _io[0x81] + _wdtRemainder / divisor; _wdtRemainder %= divisor;
            if (count > 255) _io[C.WatchdogControlRegister] |= 0x80; _io[0x81] = (byte)count;
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private ulong NextWatchdogEvent(ulong next)
    {
        if ((_io[C.WatchdogControlRegister] & 0x20) != 0) next = Math.Min(next, Ticks + (ulong)((256 - _io[0x81]) * (2 << ((_io[C.WatchdogControlRegister] & 7) * 2)) - _wdtRemainder));
        return next;
    }
}
