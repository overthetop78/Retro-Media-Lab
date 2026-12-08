using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void HandleWatchdogOverflow()
    {
        _io[C.WatchdogControlRegister] = 0x18;
        _io[0x81] = 0;
        _wdtRemainder = 0;
        _watchdogOverflowRead = false;
        _io[0x83] |= 0x80;
        _watchdogResetRead = false;
        AssertWatchdogOverflow();
    }
}
