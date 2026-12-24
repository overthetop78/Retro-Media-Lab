namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const int DetuneMagnitudeCount = 4;
    private const int DetuneKeyCodeCount = KeyCodeMask + 1;
    private const int DetuneSignedCount = DetuneMagnitudeCount * 2;
    private const int DetuneLookupLength = DetuneSignedCount * DetuneKeyCodeCount;
    private const int DetuneIndexMask = DetuneSignedCount - 1;
    private const int InvalidPhaseIncrement = -1;
    private const uint PhaseModulationFrequencyMask = 2032u;
    private const int PhaseModulationFrequencyShift = 4;
    private const int FrequencyBlockShift = 11;
    private const uint DoubledFrequencyMask = 4095u;
    private const int PhaseFrequencyScaleShift = 2;
    private const int DetuneKeyCodeShift = 5;
    private const uint PhaseIncrementMask = (1u << 17) - 1;
}
