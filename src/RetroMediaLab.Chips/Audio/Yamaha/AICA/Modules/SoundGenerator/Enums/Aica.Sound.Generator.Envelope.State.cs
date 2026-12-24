namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private enum EgState
    {
        Attack = 0,
        Decay1 = 1,
        Decay2 = 2,
        Release = 3
    }
}
