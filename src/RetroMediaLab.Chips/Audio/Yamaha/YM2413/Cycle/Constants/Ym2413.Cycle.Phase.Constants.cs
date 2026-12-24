namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private const int PhaseFractionBits = 9;
        private const uint OperatorKeyOnLatchMask = 1u << 15;
    }
}
