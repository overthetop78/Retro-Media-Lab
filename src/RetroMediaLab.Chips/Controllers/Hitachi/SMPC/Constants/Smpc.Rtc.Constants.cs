namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
public sealed partial class Smpc
{
    internal const int RtcDataLength = 7;
    private const int MicrosecondsPerSecond = 1_000_000;
    private const byte RtcLastSecond = 0x59;
    private const byte RtcLastHour = 0x23;
    private static ReadOnlySpan<byte> RtcMonthDays =>
        [0x10,0x31,0x28,0x31,0x30,0x31,0x30,0x31,0x31,0x30,0x31,0x30,0x31,0xc1,0xf5,0xff];
    private static ReadOnlySpan<byte> ColdResetRtc => [0x19, 0x93, 0x5C, 0x31, 0x23, 0x59, 0x59];
}
