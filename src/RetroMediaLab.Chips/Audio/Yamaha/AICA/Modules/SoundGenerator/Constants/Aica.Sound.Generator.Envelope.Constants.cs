namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const int EnvelopeStateCount = (int)EgState.Release + 1;
    private const uint AegMaximumAttenuation = 0x3FF;
    private const uint AegKeyOnAttenuation = 0x280;
    private const uint EnvelopeKeyRateDisabled = 0xF;
    private const uint EnvelopeRateMaximum = 0x3F;
    private const int EnvelopeRateCount = (int)EnvelopeRateMaximum + 1;
    private const int EnvelopeDecayLevelShift = 5;
    private const uint FilterBypassLevel = 0x1FF8;
    private const uint FilterBypassResonance = 4;
}
