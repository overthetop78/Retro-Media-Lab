namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void GenerateAudioFrames(Span<int> buffer, int length)
        {
            unchecked
            {
                for (int i = 0; i < length; i++)
                {
                    _melodyOutput = 0;
                    _rhythmOutput = 0;
                    AdvanceLfo();
                    MixChannel(0);
                    MixChannel(1);
                    MixChannel(2);
                    MixChannel(3);
                    MixChannel(4);
                    MixChannel(5);
                    if ((_state.rhythm & RhythmModeMask) == 0)
                    {
                        MixChannel(BassDrumChannel);
                        MixChannel(HiHatSnareChannel);
                        MixChannel(TomCymbalChannel);
                    }
                    else
                    {
                        GenerateRhythm(_state.noise_rng & 1u);
                    }
                    int sampleOutput = (_melodyOutput + _rhythmOutput * RhythmOutputGain) * MixedOutputGain;
                    buffer[i * OutputChannelCount] = sampleOutput;
                    buffer[i * OutputChannelCount + 1] = sampleOutput;
                    AdvanceSynthesisState();
                }
            }
        }
    }
}
