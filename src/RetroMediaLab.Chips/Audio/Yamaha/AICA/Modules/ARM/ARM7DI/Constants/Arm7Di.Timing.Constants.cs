using RetroMediaLab.Chips.Audio.Yamaha.AICA;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private const uint ArmCyclesPerSample = AicaInterface.ArmClock / 44100;
}
