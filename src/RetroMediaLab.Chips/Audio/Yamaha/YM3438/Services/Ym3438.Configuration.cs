namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public void Configure(uint type)
    {
        if ((type & ~(Ym2612Mode | ReadMode)) != 0)
            throw new ArgumentOutOfRangeException(nameof(type));
        chip_type = type;
    }
}
