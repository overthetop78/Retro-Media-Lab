namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
#if RML_DYNAREC_COUNTERS
    internal Action? ObserveArmSample { get; set; }
#endif

    internal void TimeStep()
    {
#if RML_DYNAREC_COUNTERS
        ObserveArmSample?.Invoke();
#endif
        Timers[0].StepOneSample();
        Timers[1].StepOneSample();
        Timers[2].StepOneSample();

        Memory.SCIPD->SAMPLE_DONE = 1;
        Memory.MCIPD->SAMPLE_DONE = 1;
        SoundGenerator.Sample();
        UpdateArmInterrupts();
        UpdateMainInterrupts();
    }
}
