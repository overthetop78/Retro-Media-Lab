namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private readonly ISmpcBus _bus;
    private SmpcState _state = new();
    private bool _intbackWaitForLine;
    private byte _lastContinueInput;
    private uint _resetGeneration;

    public Smpc(ISmpcBus bus, SmpcRegion region, DateTime initialTime)
    {
        ArgumentNullException.ThrowIfNull(bus);
        _bus = bus;
        _state.RegionId = region;
        Span<byte> rtc = _state.Rtc.Data;
        rtc[RtcCenturyIndex] = ToBcd(initialTime.Year / YearsPerCentury);
        rtc[RtcYearIndex] = ToBcd(initialTime.Year % YearsPerCentury);
        rtc[RtcWeekMonthIndex] = (byte)(((int)initialTime.DayOfWeek << BcdNibbleShift) | initialTime.Month);
        rtc[RtcDayIndex] = ToBcd(initialTime.Day);
        rtc[RtcHourIndex] = ToBcd(initialTime.Hour);
        rtc[RtcMinuteIndex] = ToBcd(initialTime.Minute);
        rtc[RtcSecondIndex] = ToBcd(initialTime.Second);
        _state.Ste = 1;
    }

    private static byte ToBcd(int value) => (byte)(((value / BcdRadix) << BcdNibbleShift) | value % BcdRadix);
}
