namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly int[] _scsp2Envelope = new int[2 * Scsp2TableLength];
    private readonly int[,] _scsp2Amplitude = new int[Scsp2WaveformCount, Scsp2TableLength];
    private readonly int[,] _scsp2Frequency = new int[Scsp2WaveformCount, Scsp2TableLength];
    private readonly int[] _scsp2LfoStep = new int[Scsp2LfoRateCount];
    private readonly int[] _scsp2AttackRate = new int[Scsp2EnvelopeRateCount];
    private readonly int[] _scsp2DecayRate = new int[Scsp2EnvelopeRateCount];
    private readonly int[] _scsp2TotalLevel = new int[Scsp2TotalLevelCount];

    private static readonly Scsp2AudioGenerator[,,,,] Scsp2AudioGenerators =
    {
        {
            {
                { { GenerateScsp2Silent, GenerateScsp2Pcm8Right }, { GenerateScsp2Pcm8Left, GenerateScsp2Pcm8Stereo } },
                { { GenerateScsp2Silent, GenerateScsp2Pcm16Right }, { GenerateScsp2Pcm16Left, GenerateScsp2Pcm16Stereo } },
            },
            {
                { { GenerateScsp2AmplitudeLfoSilent, GenerateScsp2AmplitudeLfoPcm8Right }, { GenerateScsp2AmplitudeLfoPcm8Left, GenerateScsp2AmplitudeLfoPcm8Stereo } },
                { { GenerateScsp2AmplitudeLfoSilent, GenerateScsp2AmplitudeLfoPcm16Right }, { GenerateScsp2AmplitudeLfoPcm16Left, GenerateScsp2AmplitudeLfoPcm16Stereo } },
            },
        },
        {
            {
                { { GenerateScsp2FrequencyLfoSilent, GenerateScsp2FrequencyLfoPcm8Right }, { GenerateScsp2FrequencyLfoPcm8Left, GenerateScsp2FrequencyLfoPcm8Stereo } },
                { { GenerateScsp2FrequencyLfoSilent, GenerateScsp2FrequencyLfoPcm16Right }, { GenerateScsp2FrequencyLfoPcm16Left, GenerateScsp2FrequencyLfoPcm16Stereo } },
            },
            {
                { { GenerateScsp2FrequencyAmplitudeLfoSilent, GenerateScsp2FrequencyAmplitudeLfoPcm8Right }, { GenerateScsp2FrequencyAmplitudeLfoPcm8Left, GenerateScsp2FrequencyAmplitudeLfoPcm8Stereo } },
                { { GenerateScsp2FrequencyAmplitudeLfoSilent, GenerateScsp2FrequencyAmplitudeLfoPcm16Right }, { GenerateScsp2FrequencyAmplitudeLfoPcm16Left, GenerateScsp2FrequencyAmplitudeLfoPcm16Stereo } },
            },
        },
    };
}
