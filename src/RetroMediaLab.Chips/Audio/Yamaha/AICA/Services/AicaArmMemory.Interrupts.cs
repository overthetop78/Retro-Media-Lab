using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaArmMemory
{
    private static void UpdateE68k()
    {
        if (!E68kOutput && AicaInterrupt)
        {
            E68kOutput = true;
            E68kRegisterL = AicaRegisterL;
            Arm7Di.UpdateInterruptController();
        }
    }

    internal static void InterruptChange(uint bits, uint level)
    {
        AicaInterrupt = bits != 0;
        if (AicaInterrupt)
            AicaRegisterL = level;
        UpdateE68k();
    }

    private static void AcceptE68kInterrupt()
    {
        E68kOutput = false;
        UpdateE68k();
        Arm7Di.UpdateInterruptController();
    }
}
