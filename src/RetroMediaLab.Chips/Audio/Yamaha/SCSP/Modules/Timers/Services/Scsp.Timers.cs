namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public void UpdateTimers(uint length)
    {
        for (uint sample = 0; sample < length; sample++)
        {
            StepTimer(ref _timers[0], _timerSampleCounter, TimerAInterrupt);
            StepTimer(ref _timers[1], _timerSampleCounter, TimerBInterrupt);
            StepTimer(ref _timers[2], _timerSampleCounter, TimerCInterrupt);
            _timerSampleCounter = unchecked(_timerSampleCounter + 1);
        }

        if (length != 0)
        {
            if ((_soundInterruptPending & SampleInterrupt) == 0)
                SoundInterrupt(SampleInterrupt);
            if ((_mainInterruptPending & SampleInterrupt) == 0)
                MainInterrupt(SampleInterrupt);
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
            timer.Reload = TimerReloadUnset;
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
