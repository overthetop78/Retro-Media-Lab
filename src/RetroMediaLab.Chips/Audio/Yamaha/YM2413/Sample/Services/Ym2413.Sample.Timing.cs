namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private void AdvanceSynthesisState()
        {
            AdvanceEnvelope();
            AdvancePhase();
            AdvanceNoise();
        }
    }
}
