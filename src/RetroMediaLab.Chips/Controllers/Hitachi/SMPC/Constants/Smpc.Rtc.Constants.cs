namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
public sealed partial class Smpc
{
    internal const int RtcDataLength = 7;
    private const int MicrosecondsPerSecond = 1_000_000;
    private const byte RtcLastSecond = 0x59;
    private const byte RtcLastHour = 0x23;
    private const int RtcCenturyIndex = 0;
    private const int RtcYearIndex = 1;
    private const int RtcWeekMonthIndex = 2;
    private const int RtcDayIndex = 3;
    private const int RtcHourIndex = 4;
    private const int RtcMinuteIndex = 5;
    private const int RtcSecondIndex = 6;
    private const int BcdRadix = 10;
    private const int BcdNibbleShift = 4;
    private const int YearsPerCentury = 100;
    private const int BcdLowMask = 15;
    private const int BcdHighMask = 240;
    private const int BcdLowCorrection = 6;
    private const int BcdHighCorrection = 96;
    private const int BcdHighLimit = 160;
    private const int RtcWeekdayLast = 96;
    private const int RtcWeekdayStep = 16;
    private const int RtcFebruary = 2;
    private const int RtcDecember = 12;
    private const int RtcLeapYearLowMask = 31;
    private const int RtcLeapYearLowLimit = 26;
    private const int RtcLeapYearTensMask = 16;
    private const int RtcLeapYearTensShift = 3;
    private const int RtcLeapYearRemainderMask = 3;
    private const int BcdByteLimit = 256;
}
