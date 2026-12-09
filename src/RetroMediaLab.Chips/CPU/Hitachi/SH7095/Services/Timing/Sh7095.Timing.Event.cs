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
        if ((_io[0x80] & 0x20) != 0 || _watchdogReleaseAt != 0) next = NextWatchdogEvent(next);
        if ((_io[0x1f3] & 0x38) != 0) next = NextRefreshEvent(next);
        if ((_serialReady | _serialRxSample | _serialNextClock) != 0) next = NextSerialEvent(next);
        if (_divisionCompletesAt != 0) next = Math.Min(next, _divisionCompletesAt);
        if (_physicalBus is not null) next = NextPhysicalBusEvent(next);
        _nextNonDmaEvent = next;
        _nextPeripheralEvent = NextDmaEvent(next);
    }
}
