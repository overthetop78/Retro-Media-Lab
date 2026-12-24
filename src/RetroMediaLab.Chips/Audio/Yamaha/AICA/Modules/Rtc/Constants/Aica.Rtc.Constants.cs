namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;

internal sealed unsafe partial class AicaRtc
{
    private const uint RtcEpochOffsetSeconds = (20 * 365 + 5) * 24 * 60 * 60;
    private const uint RtcRegisterAddressMask = byte.MaxValue;
    private const uint RtcHighWordAddress = 0;
    private const uint RtcLowWordAddress = 4;
    private const uint RtcWriteEnableAddress = 8;
    private const uint RtcWriteEnableMask = 1;
    private const int RtcWordBits = sizeof(ushort) * 8;
    private const uint RtcHighWordMask = (uint)ushort.MaxValue << RtcWordBits;
    private const string RtcReadLabel = "RTC R";
    private const string RtcWriteLabel = "RTC W";
}
