namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed partial class AicaSoundGenerator
{
    private const uint AdpcmStreamLoopAlignment = 4;
    private const int AdpcmNibbleBits = 4;
    private const byte AdpcmNibbleMask = (1 << AdpcmNibbleBits) - 1;
    private const int AdpcmMinimumStep = 127;
    private const int AdpcmMaximumStep = 24576;
    private const uint AdpcmDataMask = 7;
    private const uint AdpcmSignDivisor = 8;
    private const int AdpcmDifferenceShift = 3;
    private const int AdpcmStepScaleShift = 8;
}
