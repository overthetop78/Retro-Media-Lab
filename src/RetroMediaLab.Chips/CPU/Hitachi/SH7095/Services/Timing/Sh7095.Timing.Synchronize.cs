namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void SynchronizePeripherals()
    {
        if (Ticks == _peripheralTicks) return;
        int cycles = checked((int)(Ticks - _peripheralTicks)); _peripheralTicks = Ticks;
        byte timerFlags = _io[0x11], watchdogFlags = _io[0x80], serialFlags = _io[4];
        uint dma0 = Io32(0x18c), dma1 = Io32(0x19c);
        AdvanceFreeRunningTimer(cycles);
        AdvanceWatchdog(cycles);
        CompleteSerialTransmission();
        if (!_inDma && DmaReady())
        {
            RunDma(cycles);
        }
        else _dmaBudget = 0;
        if (timerFlags != _io[0x11] || watchdogFlags != _io[0x80] || serialFlags != _io[4] || dma0 != Io32(0x18c) || dma1 != Io32(0x19c)) UpdateInterrupt();
        SchedulePeripheralEvent();
    }
}
