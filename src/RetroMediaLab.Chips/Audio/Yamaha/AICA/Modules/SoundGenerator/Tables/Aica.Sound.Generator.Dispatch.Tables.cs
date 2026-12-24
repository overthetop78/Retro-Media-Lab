namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal static readonly Action<Channel>[,,] StreamStepLut = new Action<Channel>[SampleFormatCount, 2, 2];
        internal static readonly Action<Channel>[] StreamInitialStepLut = new Action<Channel>[SampleFormatCount];
        internal static readonly Action<Channel>[] AegStepLut = new Action<Channel>[EnvelopeStateCount];
        internal static readonly Action<Channel>[] FegStepLut = new Action<Channel>[EnvelopeStateCount];
    }
}
