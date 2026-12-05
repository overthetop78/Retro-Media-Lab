using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public void UpdateTimers(uint length)
    {
        for (uint sample = 0; sample < length; sample++)
        {
            StepTimer(ref _timers[0], _timerSampleCounter, 0x40);
            StepTimer(ref _timers[1], _timerSampleCounter, 0x80);
            StepTimer(ref _timers[2], _timerSampleCounter, 0x100);
            _timerSampleCounter = unchecked(_timerSampleCounter + 1);
        }

        if (!_useScsp2 && length != 0)
        {
            if ((_soundInterruptPending & 0x400) == 0)
                SoundInterrupt(0x400);
            if ((_mainInterruptPending & 0x400) == 0)
                MainInterrupt(0x400);
        }
    }

    private void StepTimer(ref Timer timer, uint sampleCounter, int interrupt)
    {
        uint mask = (1u << timer.Control) - 1;
        if ((sampleCounter & mask) != 0)
            return;

        if (timer.Reload >= 0)
        {
            timer.Counter = (byte)timer.Reload;
            timer.Reload = -1;
        }
        else
            timer.Counter = unchecked((byte)(timer.Counter + 1));

        if (timer.Counter == 0xFF)
        {
            if ((_soundInterruptPending & interrupt) == 0)
                SoundInterrupt(interrupt);
            if ((_mainInterruptPending & interrupt) == 0)
                MainInterrupt(interrupt);
        }
    }
}
