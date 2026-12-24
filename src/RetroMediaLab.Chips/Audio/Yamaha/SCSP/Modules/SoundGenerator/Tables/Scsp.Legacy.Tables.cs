namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly int[] _legacyEnvelope = new int[LegacyEnvelopeLength * 2];
    private readonly int[] _legacyLfoSawEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoSquareEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoTriangleEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoNoiseEnvelope = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoSawFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoSquareFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoTriangleFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyLfoNoiseFrequency = new int[LegacyLfoLength];
    private readonly int[] _legacyAttackRate = new int[LegacyEnvelopeRateCount];
    private readonly int[] _legacyDecayRate = new int[LegacyEnvelopeRateCount];
    private readonly int[] _legacyLfoStep = new int[LegacyLfoRateCount];
    private readonly int[] _legacyTotalLevel = new int[LegacyTotalLevelCount];
}
