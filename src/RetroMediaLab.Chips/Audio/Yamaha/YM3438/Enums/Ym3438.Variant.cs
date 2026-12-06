namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    [Flags]
    public enum Variant : uint
    {
        Ym2612Mode = 1,
        ReadMode = 2
    }
}
