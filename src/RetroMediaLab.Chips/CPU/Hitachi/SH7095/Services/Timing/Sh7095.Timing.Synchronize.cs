namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SynchronizePeripherals()
    {
        if (Ticks == _peripheralTicks && (_nextPeripheralEvent > Ticks || _inDma)) return;
        int cycles = checked((int)(Ticks - _peripheralTicks)); _peripheralTicks = Ticks;
        if (WatchdogInternalResetActive)
        {
            AdvanceWatchdogInternalReset();
            SchedulePeripheralEvent();
            return;
        }
        byte refreshFlags = (byte)(_io[0x1f3] & 0x80);
        byte timerFlags = _io[0x11], watchdogFlags = _io[0x80], serialFlags = _io[4];
        int dma0 = _io[0x18f] & 6, dma1 = _io[0x19f] & 6;
        bool dmaWasReady = !_inDma && DmaReady();
        uint generation = _signalGeneration;
        AdvanceRefreshTimer(cycles);
        AdvanceFreeRunningTimer(cycles);
        if (generation != _signalGeneration) return;
        AdvanceWatchdog(cycles);
        if (generation != _signalGeneration) return;
        CompleteSerialTransmission();
        if (generation != _signalGeneration) return;
        if (!_inDma && DmaReady())
        {
            // A request created at this endpoint cannot spend clocks preceding it.
            if (dmaWasReady) RunDma(cycles);
            else _dmaBudget = 0;
        }
        else _dmaBudget = 0;
        if (generation != _signalGeneration) return;
        if (refreshFlags != (_io[0x1f3] & 0x80) || timerFlags != _io[0x11] || watchdogFlags != _io[0x80] || serialFlags != _io[4] || dma0 != (_io[0x18f] & 6) || dma1 != (_io[0x19f] & 6)) UpdateInterrupt();
        SchedulePeripheralEvent();
    }
}
