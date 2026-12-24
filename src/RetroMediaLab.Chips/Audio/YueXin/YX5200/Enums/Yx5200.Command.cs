namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private enum Yx5200Command : byte
    {
        NextTrack = 1,
        PreviousTrack = 2,
        PlayTrack = 3,
        VolumeUp = 4,
        VolumeDown = 5,
        SetVolume = 6,
        SetEqualizer = 7,
        RepeatTrack = 8,
        SelectDevice = 9,
        Sleep = 10,
        Reset = 12,
        Resume = 13,
        Pause = 14,
        PlayFolderTrack = 15,
        SetAmplifier = 16,
        RepeatAll = 17,
        PlayMp3Track = 18,
        PlayAdvertisement = 19,
        PlayLargeFolderTrack = 20,
        StopAdvertisement = 21,
        Stop = 22,
        RepeatFolder = 23,
        Random = 24,
        SetLoop = 25,
        SetAudioEnabled = 26
    }
}
