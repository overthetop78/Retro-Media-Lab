using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    internal static void TimeStep()
    {
        Timers[0].StepOneSample();
        Timers[1].StepOneSample();
        Timers[2].StepOneSample();

        SCIPD->SAMPLE_DONE = 1;
        MCIPD->SAMPLE_DONE = 1;
        AicaSoundGenerator.Sample();
        UpdateArmInterrupts();
        UpdateSh4Interrupts();
    }
}
