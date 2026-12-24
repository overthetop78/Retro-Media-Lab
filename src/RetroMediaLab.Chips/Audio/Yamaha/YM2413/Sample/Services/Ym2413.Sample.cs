
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        public Span<int> ChannelVolumes => _channelVolumes;


        static Sample() => InitializeSynthesisTables();
        public Sample() => InitializeTimingState();
        public void Reset() => ResetState();
        public void Write(uint address, uint value) => WritePort(address, value);
        public void Update(Span<int> stereo, int samples)
        {
            if (samples < 0 || samples > stereo.Length / OutputChannelCount) throw new ArgumentOutOfRangeException(nameof(samples));
            GenerateAudioFrames(stereo, samples);
        }


    }
}
