namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    public void Configure(int type)
    {
        if ((uint)type > Enhanced) throw new ArgumentOutOfRangeException(nameof(type));
        chip_type = type;
        op_mask = type < Enhanced ? DiscreteOutputMasks : EnhancedOutputMasks;
    }
}
