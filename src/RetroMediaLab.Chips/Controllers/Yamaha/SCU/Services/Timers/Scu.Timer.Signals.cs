using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    public void SendVBlankOut()
    {
        SendInterrupt(ScuInterruptSources.VBlankOutVector, ScuInterruptSources.VBlankOutLevel, ScuInterruptSources.VBlankOutMask, ScuInterruptSources.VBlankOutStatus);
        _registers.Timer0 = 0;
        if ((_registers.T1MD & 1) != 0 && _registers.Timer0 == _registers.T0C)
            SendTimer0();
        CheckInterruptDma(1);
    }

    public void SendHBlankIn()
    {
        SendInterrupt(ScuInterruptSources.HBlankInVector, ScuInterruptSources.HBlankInLevel, ScuInterruptSources.HBlankInMask, ScuInterruptSources.HBlankInStatus);
        if ((_registers.T1MD & TimerEnabledMask) != 0)
            _registers.Timer0 = (_registers.Timer0 + 1) & Timer0CounterMask;
        if ((_registers.T1MD & 1) != 0 && _registers.Timer0 == _registers.T0C)
            SendTimer0();
        LoadTimer1();
        CheckInterruptDma(2);
    }

    public void SendTimer0()
    {
        SendInterrupt(ScuInterruptSources.Timer0Vector, ScuInterruptSources.Timer0Level, ScuInterruptSources.Timer0Mask, ScuInterruptSources.Timer0Status);
        CheckInterruptDma(3);
    }

    public void SendTimer1()
    {
        SendInterrupt(ScuInterruptSources.Timer1Vector, ScuInterruptSources.Timer1Level, ScuInterruptSources.Timer1Mask, ScuInterruptSources.Timer1Status);
        CheckInterruptDma(4);
    }
}
