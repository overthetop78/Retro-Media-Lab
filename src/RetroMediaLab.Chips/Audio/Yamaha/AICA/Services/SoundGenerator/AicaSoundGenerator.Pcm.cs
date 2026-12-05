namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        private int InterpolateSample()
        {
            int fraction = (int)StepPosition.Fp;
            int sample = FPMul(S0, 1024 - fraction, 10);
            sample += FPMul(S1, fraction, 10);
            return sample;
        }
    }
}
