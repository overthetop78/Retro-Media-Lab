using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void AdvanceWatchdog(int cycles)
    {
        uint generation = _signalGeneration;
        if (_watchdogReleaseAt != 0 && Ticks >= _watchdogReleaseAt)
        {
            _watchdogReleaseAt = 0; WatchdogOverflowChanged?.Invoke(false);
            if (generation != _signalGeneration) return;
        }
        if ((_io[C.WatchdogControlRegister] & 0x20) != 0)
        {
            int divisor = WatchdogDivisor; _wdtRemainder += cycles;
            int count = _io[0x81] + _wdtRemainder / divisor; _wdtRemainder %= divisor;
            _io[0x81] = (byte)count;
            if (count > 255)
            {
                if ((_io[C.WatchdogControlRegister] & 0x40) == 0) _io[C.WatchdogControlRegister] |= 0x80;
                else HandleWatchdogOverflow();
            }
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private ulong NextWatchdogEvent(ulong next)
    {
        if ((_io[C.WatchdogControlRegister] & 0x20) != 0) next = Math.Min(next, Ticks + (ulong)((256 - _io[0x81]) * (WatchdogDivisor) - _wdtRemainder));
        if (_watchdogReleaseAt != 0) next = Math.Min(next, _watchdogReleaseAt);
        return next;
    }

    private int WatchdogDivisor => (_io[C.WatchdogControlRegister] & 7) switch
    {
        0 => 2, 1 => 64, 2 => 128, 3 => 256, 4 => 512, 5 => 1024, 6 => 4096, _ => 8192
    };
}
