namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly SlotPanGains[] _panGains = new SlotPanGains[SoundSlotCount];

    private struct SlotPanGains
    {
        // Derived Q14 coefficients; not additional hardware registers.
        public int DirectGainLeft;
        public int DirectGainRight;
        public int EffectGainLeft;
        public int EffectGainRight;
    }

}
