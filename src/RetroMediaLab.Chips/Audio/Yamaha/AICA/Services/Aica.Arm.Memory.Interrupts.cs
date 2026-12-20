using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaArmMemory
{
    private void UpdateE68k()
    {
        if (!E68kOutput && AicaInterrupt)
        {
            E68kOutput = true;
            E68kRegisterL = AicaRegisterL;
            _aica.Arm.UpdateInterruptController();
        }
    }

    internal void InterruptChange(uint bits, uint level)
    {
        AicaInterrupt = bits != 0;
        if (AicaInterrupt)
            AicaRegisterL = level;
        UpdateE68k();
    }

    private void AcceptE68kInterrupt()
    {
        E68kOutput = false;
        UpdateE68k();
        _aica.Arm.UpdateInterruptController();
    }
}
