namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int PipelineLfoRateCount = 32;
    private const ushort PipelineInitialAttenuation = 0x280;
    private const int PipelineOutputCount = 18;
    private const int PipelinePanGainBits = 14;
    private const int PipelineFastEnvelopeRate = 0x30;
    private const int PipelineMaximumEnvelopeRate = 0x3C;
    private const int PipelineKeyScaleDisabled = 0xF;
    private const uint PipelineEnvelopeStepPhaseMask = 3;
    private const uint PipelineMaximumVolumeShift = 31;
    private const int PipelinePhaseFractionBits = 18;
    private const int PipelinePhaseFractionMask = (1 << PipelinePhaseFractionBits) - 1;
    private const int PipelineInactiveAttenuation = 0x3BF;
    private const ushort PipelineEnvelopeMaximum = 0x3FF;
    private const int PipelineLfoPhaseCount = 256;
    private const int PipelineLfoPhaseMask = PipelineLfoPhaseCount - 1;
}
