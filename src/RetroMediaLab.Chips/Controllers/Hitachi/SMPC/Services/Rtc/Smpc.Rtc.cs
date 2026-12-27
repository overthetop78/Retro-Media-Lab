namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    // Mednafen smpc.cpp, CMD_SETTIME and RTC_IncTime.
    private void SetTime()
    {
        _state.Rtc.Microseconds = 0;
        _state.Ste = 1;
        _state.CommandInputs.AsSpan(0, RtcDataLength).CopyTo(_state.Rtc.Data);
    }

    private static int IncrementRtcBcd(byte value)
    {
        int next = (value & BcdLowMask) + 1;
        if (next >= BcdRadix)
            next += BcdLowCorrection;
        next += value & BcdHighMask;
        if (next >= BcdHighLimit)
            next += BcdHighCorrection;
        return next;
    }

    private void IncrementRtcTime()
    {
        Span<byte> rtc = _state.Rtc.Data;
        if (rtc[RtcSecondIndex] != RtcLastSecond)
        {
            rtc[RtcSecondIndex] = unchecked((byte)IncrementRtcBcd(rtc[RtcSecondIndex]));
            return;
        }
        rtc[RtcSecondIndex] = 0;
        if (rtc[RtcMinuteIndex] != RtcLastSecond)
        {
            rtc[RtcMinuteIndex] = unchecked((byte)IncrementRtcBcd(rtc[RtcMinuteIndex]));
            return;
        }
        rtc[RtcMinuteIndex] = 0;
        if (rtc[RtcHourIndex] != RtcLastHour)
        {
            rtc[RtcHourIndex] = unchecked((byte)IncrementRtcBcd(rtc[RtcHourIndex]));
            return;
        }
        rtc[RtcHourIndex] = 0;

        if (rtc[RtcWeekMonthIndex] >= RtcWeekdayLast)
            rtc[RtcWeekMonthIndex] &= BcdLowMask;
        else
            rtc[RtcWeekMonthIndex] += RtcWeekdayStep;

        ReadOnlySpan<byte> monthDays = RtcMonthDays;
        int month = rtc[RtcWeekMonthIndex] & BcdLowMask;
        int lastDay = monthDays[month];
        if (month == RtcFebruary && (rtc[RtcYearIndex] & RtcLeapYearLowMask) < RtcLeapYearLowLimit && ((rtc[RtcYearIndex] + ((rtc[RtcYearIndex] & RtcLeapYearTensMask) >> RtcLeapYearTensShift)) & RtcLeapYearRemainderMask) == 0)
            lastDay++;

        if (rtc[RtcDayIndex] < lastDay)
        {
            rtc[RtcDayIndex] = unchecked((byte)IncrementRtcBcd(rtc[RtcDayIndex]));
            return;
        }
        rtc[RtcDayIndex] = 1;
        if (month != RtcDecember)
        {
            rtc[RtcWeekMonthIndex]++;
            return;
        }

        rtc[RtcWeekMonthIndex] = (byte)((rtc[RtcWeekMonthIndex] & BcdHighMask) | 1);
        int year = IncrementRtcBcd(rtc[RtcYearIndex]);
        rtc[RtcYearIndex] = unchecked((byte)year);
        if (year >= BcdByteLimit)
            rtc[RtcCenturyIndex] = unchecked((byte)IncrementRtcBcd(rtc[RtcCenturyIndex]));
    }
}
