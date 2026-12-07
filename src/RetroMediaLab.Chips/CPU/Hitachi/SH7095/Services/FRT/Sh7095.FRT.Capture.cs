namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    /// <summary>Latch the free-running counter on the board's input-capture strobe.</summary>
    public void CaptureTimerInput()
    {
        Cpu.SynchronizeBusClock(); SynchronizePeripherals();
        _io[0x18] = _io[0x12]; _io[0x19] = _io[0x13]; _io[0x11] |= 0x80;
        UpdateInterrupt(); SchedulePeripheralEvent();
    }
}
