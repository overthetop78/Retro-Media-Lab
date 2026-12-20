namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

public enum Yx5200PlaybackState : byte
{
    Stopped = 0,
    Playing = 1,
    Paused = 2,
    Sleeping = 8
}
