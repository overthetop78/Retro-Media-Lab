using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal void Init()
    {
        Memory.InitMem();
        Rtc.Init();

        SoundGenerator.Init();
        Arm.Init();
        ResynchronizeMainInterrupt();
    }

    internal void Reset(bool hard)
    {
        if (hard)
        {
            Memory.InitMem();
            SoundGenerator.Term();
            SoundGenerator.Init();
        }

        for (uint i = 0; i < Timers.Length; i++)
            Timers[i].Init(Memory.Registers, i);

        Rtc.Reset(hard);
        Port.ResetControlRegisters();
        Arm.Reset();
        ResynchronizeMainInterrupt();
    }

    internal void Term()
    {
        try
        {
            Arm.Term();
        }
        finally
        {
            try
            {
                SoundGenerator.Term();
            }
            finally
            {
                Memory.TermMem();
            }
        }
    }
}
