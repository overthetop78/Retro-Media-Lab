namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private struct LoopState
    {
        internal uint Lsa;
        internal uint Lea;
        internal uint AlignedLea;
        internal byte Looped;
    }
}
