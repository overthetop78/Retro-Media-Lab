using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    internal static void Init()
    {
        InitMem();
        AicaRtc.Init();

        AicaSoundGenerator.Init();
        Arm7Di.Init();
        ResynchronizeMainInterrupt();
    }

    internal static void Reset(bool hard)
    {
        if (hard)
        {
            InitMem();
            AicaSoundGenerator.Term();
            AicaSoundGenerator.Init();
        }

        for (uint i = 0; i < Timers.Length; i++)
            Timers[i].Init(Registers, i);

        AicaRtc.Reset(hard);
        AicaInterface.ResetControlRegisters();
        Arm7Di.Reset();
        ResynchronizeMainInterrupt();
    }

    internal static void Term()
    {
        try
        {
            Arm7Di.Term();
        }
        finally
        {
            try
            {
                AicaSoundGenerator.Term();
            }
            finally
            {
                TermMem();
            }
        }
    }
}
