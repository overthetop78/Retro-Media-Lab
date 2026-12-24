namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private const int LfoOutputCycle = 0;
    private const int EnvelopeAdvanceCycle = 1;
    private const int ReadbackCycle = 2;
    private const int EnvelopeSecondAdvanceCycle = 13;
    private const int FinalPipelineCycle = OperatorCount - 1;
    private const int EnvelopeTickPeriod = 3;
    private const int EnvelopeLatchQuotient = 2;
    private const int EnvelopeCounterBits = 12;
    private const int EnvelopeCounterMask = (1 << EnvelopeCounterBits) - 1;
    private const int EnvelopeLowCounterMask = 3;
    private const int PhaseReadbackOperator = 21;
    private const uint PhaseReadbackMask = 1023u;
    private const int LfoPhaseShift = 2;
    private const int LfoHalfCycleMask = 64;
    private const int LfoTriangleMask = 63;
    private const int LfoAmplitudeShift = 1;
    private const int LfoIncrementTestBit = 1;
    private const int EnvelopeTimerTestBit = 5;
    private const int SpecialFrequency1Cycle = 1;
    private const int SpecialFrequency2Cycle = 7;
    private const int SpecialFrequency3Cycle = 13;
    private const int NormalFrequencyCycle = 19;
}
