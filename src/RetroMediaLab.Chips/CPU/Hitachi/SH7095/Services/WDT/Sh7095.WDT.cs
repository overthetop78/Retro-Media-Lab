using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _wdtRemainder;

    private bool _watchdogOverflowRead, _watchdogResetRead;

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteWatchdog(ushort value)
    {
        if (WatchdogInternalResetActive) return;
        byte key = (byte)(value >> 8);
        byte data = (byte)value;
        if (key == 0xa5)
        {
            byte previous = _io[Sh7095Constants.WatchdogControlRegister];
            int overflow = previous & 0x80;
            if (_watchdogOverflowRead && (data & 0x80) == 0)
            {
                overflow = 0;
                _watchdogOverflowRead = false;
            }
            byte next = (byte)(overflow | (data & 0x67) | 0x18);
            // As for BSC CKS, restarting the divider phase on a changed source is an explicit emulation assumption.
            if (((previous ^ next) & 7) != 0) _wdtRemainder = 0;
            _io[Sh7095Constants.WatchdogControlRegister] = next;
        }
        else if (key == 0x5a) _io[0x81] = data;
    }
    private void WriteWatchdogReset(ushort value)
    {
        if (WatchdogInternalResetActive) return;
        if ((value >> 8) == 0x5a)
            _io[0x83] = (byte)((_io[0x83] & 0x80) | (value & 0x60) | 0x1f);
        else if (value == 0xa500 && _watchdogResetRead)
        {
            _io[0x83] &= 0x7f;
            _watchdogResetRead = false;
        }
    }

}
