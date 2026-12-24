namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const int LfoPhaseBits = 8;
    private const int LfoPhaseCount = 1 << LfoPhaseBits;
    private const int LfoWaveformCount = (int)LfoType.Random + 1;
    private const int LfoPeriodOctaveShift = 2;
    private const int LfoPeriodFineMask = (1 << LfoPeriodOctaveShift) - 1;
    private const int LfoPeriodBase = 128;
}
