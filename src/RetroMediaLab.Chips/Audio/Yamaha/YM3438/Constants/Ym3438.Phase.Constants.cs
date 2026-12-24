namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private const int PhaseFrequencyHighShift = 4;
    private const int PhaseModulationQuarterMask = 15;
    private const int PhaseModulationMirrorMask = 8;
    private const int PhaseModulationSignMask = 16;
    private const int PhaseModulationDepthShift = 3;
    private const int PhaseModulationDepthThreshold = 5;
    private const int PhaseModulationScaleShift = 2;
    private const uint PhaseFrequencyMask = 4095u;
    private const int DetuneMagnitudeMask = 3;
    private const int DetuneSignMask = 4;
    private const int DetuneKeyCodeMaximum = 28;
    private const int DetuneNoteMask = 3;
    private const int DetuneNoteShift = 2;
    private const int DetuneBlockBias = 9;
    private const int DetuneHighMagnitudeBit = 2;
    private const uint PhaseBaseFrequencyMask = 131071u;
    private const uint PhaseAccumulatorMask = 1048575u;
    private const uint PhaseIncrementResetDelay = 20u;
    private const uint PhaseAdvanceDelay = 19u;
    private const int PhaseResetTestBit = 3;
}
