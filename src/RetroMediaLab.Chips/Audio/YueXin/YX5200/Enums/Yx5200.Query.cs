namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private enum Yx5200Query : byte
    {
        CurrentState = 0x42,
        Volume = 0x43,
        Equalizer = 0x44,
        ReservedMode = 0x45,
        FirmwareVersion = 0x46,
        UsbTrackCount = 0x47,
        SdTrackCount = 0x48,
        FlashTrackCount = 0x49,
        UsbCurrentTrack = 0x4B,
        SdCurrentTrack = 0x4C,
        FlashCurrentTrack = 0x4D
    }
}
