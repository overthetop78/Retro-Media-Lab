namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _nextNonDmaEvent;

    private void SchedulePeripheralEvent()
    {
        if (InStandby) { _nextPeripheralEvent = _nextNonDmaEvent = _standbyWakeDeadline == 0 ? ulong.MaxValue : _standbyWakeDeadline; return; }
        if (WatchdogInternalResetActive)
        {
            _nextPeripheralEvent = _watchdogReleaseAt == 0 ? _watchdogInternalResetUntil
                : Math.Min(_watchdogInternalResetUntil, _watchdogReleaseAt);
            if (_busTransaction.Phase != Enums.Sh7095BscPhase.Idle)
                _nextPeripheralEvent = NextPhysicalBusEvent(_nextPeripheralEvent);
            _nextNonDmaEvent = _nextPeripheralEvent;
            return;
        }
        ulong next = ulong.MaxValue;
        next = NextFreeRunningTimerEvent(next);
        next = NextWatchdogEvent(next);
        next = NextRefreshEvent(next);
        next = NextSerialEvent(next);
        next = NextDivisionEvent(next);
        next = NextPhysicalBusEvent(next);
        _nextNonDmaEvent = next;
        next = NextDmaEvent(next);
        _nextPeripheralEvent = next;
    }
}
