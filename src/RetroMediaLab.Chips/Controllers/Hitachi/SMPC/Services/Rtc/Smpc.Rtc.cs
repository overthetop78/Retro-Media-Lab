namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{

    // Mednafen smpc.cpp, CMD_SETTIME and RTC_IncTime.
    private void SetTime()
    {
        _state.Rtc.Microseconds = 0;
        _state.Rtc.Valid = true;
        _state.Ste = 1;
        _state.CommandInputs.AsSpan(0, RtcDataLength).CopyTo(_state.Rtc.Data);
    }

    private static int IncrementRtcBcd(byte value)
    {
        int next = (value & 0xF) + 1;
        if (next >= 0xA)
            next += 0x06;
        next += value & 0xF0;
        if (next >= 0xA0)
            next += 0x60;
        return next;
    }

    private void IncrementRtcTime()
    {
        Span<byte> rtc = _state.Rtc.Data;
        if (rtc[6] != RtcLastSecond)
        {
            rtc[6] = unchecked((byte)IncrementRtcBcd(rtc[6]));
            return;
        }
        rtc[6] = 0;
        if (rtc[5] != RtcLastSecond)
        {
            rtc[5] = unchecked((byte)IncrementRtcBcd(rtc[5]));
            return;
        }
        rtc[5] = 0;
        if (rtc[4] != RtcLastHour)
        {
            rtc[4] = unchecked((byte)IncrementRtcBcd(rtc[4]));
            return;
        }
        rtc[4] = 0;

        if (rtc[2] >= 0x60)
            rtc[2] &= 0x0F;
        else
            rtc[2] += 0x10;

        ReadOnlySpan<byte> monthDays = RtcMonthDays;
        int month = rtc[2] & 0x0F;
        int lastDay = monthDays[month];
        if (month == 2 && (rtc[1] & 0x1F) < 0x1A && ((rtc[1] + ((rtc[1] & 0x10) >> 3)) & 3) == 0)
            lastDay++;

        if (rtc[3] < lastDay)
        {
            rtc[3] = unchecked((byte)IncrementRtcBcd(rtc[3]));
            return;
        }
        rtc[3] = 1;
        if (month != 0x0C)
        {
            rtc[2]++;
            return;
        }

        rtc[2] = (byte)((rtc[2] & 0xF0) | 1);
        int year = IncrementRtcBcd(rtc[1]);
        rtc[1] = unchecked((byte)year);
        if (year >= 0x100)
            rtc[0] = unchecked((byte)IncrementRtcBcd(rtc[0]));
    }
}
