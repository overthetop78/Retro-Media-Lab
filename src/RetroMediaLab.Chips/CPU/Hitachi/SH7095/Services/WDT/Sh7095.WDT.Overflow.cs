using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void HandleWatchdogOverflow()
    {
        byte resetControl = _io[Sh7095Constants.WatchdogResetControlRegister];
        uint generation = _signalGeneration;
        _io[Sh7095Constants.WatchdogControlRegister] = 0x18;
        _io[0x81] = 0;
        _wdtRemainder = 0;
        _watchdogOverflowRead = false;
        _io[0x83] |= 0x80;
        _watchdogResetRead = false;
        if ((resetControl & Sh7095Constants.WatchdogResetEnable) != 0)
        {
            bool publish = AssertWatchdogOverflow(false);
            ResetCore((resetControl & Sh7095Constants.WatchdogResetSelect) != 0 ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn,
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
