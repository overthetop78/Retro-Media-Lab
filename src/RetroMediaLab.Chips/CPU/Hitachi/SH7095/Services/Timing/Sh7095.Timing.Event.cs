namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SchedulePeripheralEvent()
    {
        if (WatchdogInternalResetActive)
        {
            _nextPeripheralEvent = _watchdogReleaseAt == 0 ? _watchdogInternalResetUntil
                : Math.Min(_watchdogInternalResetUntil, _watchdogReleaseAt);
            return;
        }
        ulong next = ulong.MaxValue;
        next = NextFreeRunningTimerEvent(next);
        next = NextWatchdogEvent(next);
        next = NextRefreshEvent(next);
        next = NextSerialEvent(next);
        if (!_inDma && DmaReady()) next = Math.Min(next, Ticks + (ulong)Math.Max(1, 2 - _dmaBudget));
        _nextPeripheralEvent = next;
    }
}
