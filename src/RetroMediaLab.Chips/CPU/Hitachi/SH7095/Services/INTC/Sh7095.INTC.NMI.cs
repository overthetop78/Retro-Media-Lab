namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _nmiInput = true;
    private bool _nmiPending;

    public void SetNmiInput(bool high)
    {
        if (_nmiInput == high) return;
        uint generation = _signalGeneration;
        SynchronizePeripherals();
        if (generation != _signalGeneration || _nmiInput == high) return;
        bool rising = !_nmiInput && high;
        _nmiInput = high;
        if (rising == ((_io[0xe0] & 1) != 0))
        {
            _nmiPending = true;
            _io[0x1b3] |= 2;
            _dmaStatusRead &= unchecked((byte)~2);
            BeginStandbyWakeup();
            UpdateInterrupt();
            SchedulePeripheralEvent();
        }
    }
}
