namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const uint LfoPhaseMask = 0x1Fu;
    private const uint LfoAmplitudeMaximum = 126u;
    private const int LfoCounterMask = 127;
    private const int LfoHalfCycle = 64;
    private const int LfoTriangleMask = 63;
    private const int LfoAmplitudeShift = 1;
    private const int LfoPhaseStepShift = 2;
}
