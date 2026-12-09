namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool SynchronizeRegisterAccess()
    {
        uint generation = _signalGeneration;
        SynchronizePeripherals();
        if (generation == _signalGeneration) return true;
        if (_cpuTransition != CpuTransition.None) AbortCpuTransition();
        return false;
    }

    private void SynchronizePeripherals()
    {
        if (Ticks == _peripheralTicks && (_nextPeripheralEvent > Ticks || _inDma || _processingPhysicalBus)) return;
        int cycles = checked((int)(Ticks - _peripheralTicks)); _peripheralTicks = Ticks;
        if (InStandby)
        {
            uint standbyGeneration = _signalGeneration;
            HoldPhysicalBusClocks(cycles);
            if (_divisionCompletesAt != 0) _divisionCompletesAt += (uint)cycles;
            AdvanceStandbyClocks(cycles);
            if (standbyGeneration == _signalGeneration) SchedulePeripheralEvent();
            return;
        }
        if (WatchdogInternalResetActive)
        {
            uint resetGeneration = _signalGeneration;
            AdvanceWatchdogInternalReset();
            if (resetGeneration != _signalGeneration) return;
            if (_busTransaction.Phase != Enums.Sh7095BscPhase.Idle) AdvancePhysicalBus();
            SchedulePeripheralEvent();
            return;
        }
        byte refreshFlags = (byte)(_io[0x1f3] & 0x80);
        byte timerFlags = _io[0x11], watchdogFlags = _io[0x80], serialFlags = _io[4];
        int dma0 = _io[0x18f] & 6, dma1 = _io[0x19f] & 6;
        uint generation = _signalGeneration;
        if (_divisionCompletesAt != 0 && _divisionCompletesAt <= Ticks) AdvanceDivision();
        if ((_io[0x1f3] & 0x38) != 0) AdvanceRefreshTimer(cycles);
        if (cycles != 0) AdvanceFreeRunningTimer(cycles);
        if (generation != _signalGeneration) return;
        if ((_io[0x80] & 0x20) != 0 || _watchdogReleaseAt != 0) AdvanceWatchdog(cycles);
        if (generation != _signalGeneration) return;
        if ((_serialReady | _serialRxSample | _serialNextClock) != 0) CompleteSerialTransmission();
        if (generation != _signalGeneration) return;
        if (_physicalBus is not null) AdvancePhysicalBus();
        if (generation != _signalGeneration) return;
        AdvanceDma();
        if (generation != _signalGeneration) return;
        if (refreshFlags != (_io[0x1f3] & 0x80) || timerFlags != _io[0x11] || watchdogFlags != _io[0x80] || serialFlags != _io[4] || dma0 != (_io[0x18f] & 6) || dma1 != (_io[0x19f] & 6)) UpdateInterrupt();
        SchedulePeripheralEvent();
    }
}
