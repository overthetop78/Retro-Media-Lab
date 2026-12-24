namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private enum Yx5200AdKey : byte
    {
        ToggleInterruptMode = 1,
        CycleDevice = 2,
        RepeatAll = 3,
        PlayPause = 4,
        Previous = 5,
        Next = 6
    }
}
