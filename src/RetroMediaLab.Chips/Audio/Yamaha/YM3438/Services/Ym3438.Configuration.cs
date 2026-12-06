namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private void OPN2_SetChipType(uint type)
    {
        unchecked
        {
            chip_type = type;
        }
    }
}
