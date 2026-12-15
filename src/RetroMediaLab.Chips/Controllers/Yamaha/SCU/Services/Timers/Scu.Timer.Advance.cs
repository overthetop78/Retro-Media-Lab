namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void SetTimerMode(uint value)
    {
        _registers.T1MD = value & (TimerEnabledMask | Timer1SelectedLineMask);
        if ((_registers.T1MD & TimerEnabledMask) == 0)
        {
            _registers.Timer0 = 0;
            _timer1Running = false;
            _timer1CycleRemainder = 0;
        }
    }

    private void LoadTimer1()
    {
        if (_timer1Running || (_registers.T1MD & TimerEnabledMask) == 0)
            return;
        _registers.Timer1 = _registers.T1S == 0 ? Timer1ZeroCount : _registers.T1S;
        _timer1CycleRemainder = 0;
        _timer1Running = true;
    }

    private uint Timer1CyclesUntilExpiry => _registers.Timer1 * TimerClockDivider - _timer1CycleRemainder;

    private void AdvanceTimer1(uint cycles)
    {
        uint total = cycles + _timer1CycleRemainder;
        uint ticks = total / TimerClockDivider;
        _timer1CycleRemainder = total % TimerClockDivider;
        _registers.Timer1 -= ticks;
        if (_registers.Timer1 != 0)
            return;
        _timer1Running = false;
        if ((_registers.T1MD & Timer1SelectedLineMask) == 0 || _registers.Timer0 == _registers.T0C)
            SendTimer1();
    }

    public void Execute(uint cycles)
    {
        while (_timer1Running && cycles != 0)
        {
            uint slice = Math.Min(cycles, Timer1CyclesUntilExpiry);
            ExecuteSlice(slice);
            AdvanceTimer1(slice);
            cycles -= slice;
        }

        if (cycles != 0)
            ExecuteSlice(cycles);
    }
}
