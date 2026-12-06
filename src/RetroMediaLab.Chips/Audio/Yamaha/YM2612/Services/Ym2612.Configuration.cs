namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void YM2612Config(int type)
    {
        chip_type = type;
        op_mask = type < Enhanced ? DiscreteOutputMasks : EnhancedOutputMasks;
    }
}
