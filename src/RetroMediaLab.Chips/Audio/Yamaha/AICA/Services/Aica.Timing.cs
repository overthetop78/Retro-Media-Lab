using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal void TimeStep()
    {
        Timers[0].StepOneSample();
        Timers[1].StepOneSample();
        Timers[2].StepOneSample();

        Memory.SCIPD->SAMPLE_DONE = 1;
        Memory.MCIPD->SAMPLE_DONE = 1;
        SoundGenerator.Sample();
        UpdateArmInterrupts();
        UpdateSh4Interrupts();
    }
}
