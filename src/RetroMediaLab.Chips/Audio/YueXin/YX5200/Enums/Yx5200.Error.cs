namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private enum Yx5200Error : ushort
    {
        Sleeping = 2,
        InvalidSerialFrame = 3,
        ChecksumMismatch = 4,
        ParameterOutOfRange = 5,
        MediaUnavailable = 6,
        AdvertisementState = 7
    }
}
