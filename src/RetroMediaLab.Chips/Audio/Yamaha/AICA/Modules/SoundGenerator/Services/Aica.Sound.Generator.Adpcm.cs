namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        private void ResetAdpcm()
        {
            Adpcm.Step = AdpcmMinimumStep;
            Adpcm.LoopStartStep = 0;
            Adpcm.LoopStartPreviousSample = 0;
            Adpcm.InLoop = false;
            S0 = 0;
        }
    }

    private static int DecodeAdpcm(uint nibble, int previous, ref int step)
    {
        int sign = unchecked((int)(1 - 2 * (nibble / AdpcmSignDivisor)));
        uint data = nibble & AdpcmDataMask;
        int value = (step * AdpcmScale[data]) >> AdpcmDifferenceShift;
        if (value > short.MaxValue)
            value = short.MaxValue;
        value = sign * value + previous;

        step = (step * AdpcmQs[data]) >> AdpcmStepScaleShift;
        step = Math.Clamp(step, AdpcmMinimumStep, AdpcmMaximumStep);

        return Math.Clamp(value, short.MinValue, short.MaxValue);
    }
}
