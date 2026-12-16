namespace RetroMediaLab.Infrastructure.Hardware.Media;

internal static class WindowsOpticalScsiConstants
{
    internal const byte ReadCd = 0xBE;
    internal const byte AudioSectorType = 0x04;
    internal const byte AudioUserData = 0x10;
    internal const byte DataSectorComponents = 0xF8;
    internal const byte RawPwSubchannels = 0x01;
    internal const int LbaOffset = 2;
    internal const string IncompleteCdFrameTransfer =
        "The drive returned an incomplete CD frame transfer at LBA {0}.";
}
