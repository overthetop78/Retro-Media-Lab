using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _wdtRemainder;

    private bool _watchdogOverflowRead;

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteWatchdog(ushort value)
    {
        byte key = (byte)(value >> 8);
        byte data = (byte)value;
        if (key == 0xa5)
        {
            byte previous = _io[C.WatchdogControlRegister];
            int overflow = previous & 0x80;
            if (_watchdogOverflowRead && (data & 0x80) == 0)
            {
                overflow = 0;
                _watchdogOverflowRead = false;
            }
            _io[C.WatchdogControlRegister] = (byte)(overflow | (data & 0x67) | 0x18);
        }
        else if (key == 0x5a) _io[0x81] = data;
    }
}
