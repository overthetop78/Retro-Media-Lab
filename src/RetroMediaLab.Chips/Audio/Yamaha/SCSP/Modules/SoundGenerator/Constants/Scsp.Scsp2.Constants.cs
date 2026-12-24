namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int Scsp2TableMask = Scsp2TableLength - 1;
    private const int Scsp2VolumeBits = 10;
    private const int Scsp2VolumeUnit = 1 << Scsp2VolumeBits;
    private const int Scsp2MaximumOctaveShift = 15;
    private const int Scsp2KeyScaleDisabledShift = 4;
    private const int Scsp2SampleRate = 44100;
    private const int Scsp2WaveformCount = 4;
    private const int Scsp2LfoRateCount = 32;
    private const int Scsp2EnvelopeRateCount = 78;
    private const int Scsp2TotalLevelCount = 256;
    private const int Scsp2TableLength = 1024;
    private const int Scsp2FractionBits = 10;
    private const int Scsp2DecayStart = Scsp2TableLength << Scsp2FractionBits;
    private const int Scsp2DecayEnd = ((2 * Scsp2TableLength) << Scsp2FractionBits) - 1;
    private const int Scsp2AttackTime = 8 * Scsp2SampleRate;
    private const int Scsp2DecayTime = 12 * Scsp2AttackTime;
}
