namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed partial class AicaSoundGenerator
{
    private struct AdpcmState
    {
        internal int Step;
        internal int LoopStartStep;
        internal int LoopStartPreviousSample;
        internal bool InLoop;
    }
}
