using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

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
        if ((_io[Sh7095Constants.WatchdogControlRegister] & 0x20) != 0)
        {
            int shift = GetWatchdogShift(_io[Sh7095Constants.WatchdogControlRegister]);
            long elapsed = (long)_wdtRemainder + cycles;
            int count = _io[0x81] + (int)(elapsed >> shift);
            _wdtRemainder = (int)(elapsed & ((1 << shift) - 1));
            _io[0x81] = (byte)count;
            if (count > 255)
            {
                if ((_io[Sh7095Constants.WatchdogControlRegister] & 0x40) == 0) _io[Sh7095Constants.WatchdogControlRegister] |= 0x80;
                else HandleWatchdogOverflow();
            }
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private ulong NextWatchdogEvent(ulong next)
    {
        byte control = _io[Sh7095Constants.WatchdogControlRegister];
        if ((control & 0x20) != 0)
        {
            if ((control & 0xc0) == 0x80) next = Math.Min(next, Ticks + int.MaxValue);
            else
            {
                int remaining = ((256 - _io[0x81]) << GetWatchdogShift(control)) - _wdtRemainder;
                next = Math.Min(next, Ticks + (ulong)remaining);
            }
        }
        if (_watchdogReleaseAt != 0) next = Math.Min(next, _watchdogReleaseAt);
        return next;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static int GetWatchdogShift(byte control) => (control & 7) switch
    {
        0 => 1, 1 => 6, 2 => 7, 3 => 8, 4 => 9, 5 => 10, 6 => 12, _ => 13
    };
}
