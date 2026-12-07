using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int _wdtRemainder;

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteWatchdog(ushort v)
    {
        if ((v >> 8) == 0xa5) _io[C.WatchdogControlRegister] = (byte)v;
        if ((v >> 8) == 0x5a) _io[0x81] = (byte)v;
    }
}
