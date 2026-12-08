using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void HandleWatchdogOverflow()
    {
        byte resetControl = _io[C.WatchdogResetControlRegister];
        uint generation = _signalGeneration;
        _io[C.WatchdogControlRegister] = 0x18;
        _io[0x81] = 0;
        _wdtRemainder = 0;
        _watchdogOverflowRead = false;
        _io[0x83] |= 0x80;
        _watchdogResetRead = false;
        if ((resetControl & C.WatchdogResetEnable) != 0)
        {
            bool publish = AssertWatchdogOverflow(false);
            ResetCore((resetControl & C.WatchdogResetSelect) != 0 ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn,
                Sh7095ResetOrigin.Watchdog);
            if (_signalGeneration == generation && _pendingBusReset == 2)
            {
                // The reset pulse starts now; only completion of the engaged bus access is deferred.
                if (publish) WatchdogOverflowChanged?.Invoke(true);
                return;
            }
            if (_signalGeneration != unchecked(generation + 1)) return;
            if (publish) WatchdogOverflowChanged?.Invoke(true);
        }
        else AssertWatchdogOverflow();
    }
}
