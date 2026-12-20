using Hd146818Constants = RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Constants.Hd146818Constants;
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;

namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;

public sealed partial class Hd146818
{
    /// <summary>Initializes the calendar from a value supplied by the owner.</summary>
    public void SetCalendar(DateTime value)
    {
        var control = ReadRegister(Hd146818Constants.StatusB);
        WriteRegister(Hd146818Constants.StatusB, (byte)(control | Hd146818Constants.StopUpdates));
        byte EncodeField(int field) => (control & Hd146818Constants.BinaryData) != 0 ? (byte)field : (byte)((field / 10 << 4) | field % 10);
        WriteRegister(Hd146818Constants.Seconds, EncodeField(value.Second));
        WriteRegister(Hd146818Constants.Minutes, EncodeField(value.Minute));
        var hours = (control & Hd146818Constants.TwentyFourHour) != 0 ? EncodeField(value.Hour)
            : (byte)(EncodeField((value.Hour + Hd146818Constants.HoursPerHalfDay - 1) % Hd146818Constants.HoursPerHalfDay + 1)
                | (value.Hour >= Hd146818Constants.HoursPerHalfDay ? Hd146818Constants.Afternoon : 0));
        WriteRegister(Hd146818Constants.Hours, hours);
        WriteRegister(Hd146818Constants.DayOfWeek, EncodeField((int)value.DayOfWeek + 1));
        WriteRegister(Hd146818Constants.Day, EncodeField(value.Day));
        WriteRegister(Hd146818Constants.Month, EncodeField(value.Month));
        WriteRegister(Hd146818Constants.Year, EncodeField(value.Year % Hd146818Constants.CenturyYears));
        WriteRegister(Hd146818Constants.StatusB, control);
    }

    private int? _initialMonthLength;
    private bool _autumnAdjustmentDone;

    private void PrepareCalendarInitialization()
    {
        _initialMonthLength = null;
        _autumnAdjustmentDone = false;
        var hour = Decode((byte)(_registers[Hd146818Constants.Hours] & Hd146818Constants.SevenBits));
        if ((_registers[Hd146818Constants.StatusB] & Hd146818Constants.TwentyFourHour) == 0)
            hour = hour % Hd146818Constants.HoursPerHalfDay + ((_registers[Hd146818Constants.Hours] & Hd146818Constants.Afternoon) != 0 ? Hd146818Constants.HoursPerHalfDay : 0);
        if (hour != Hd146818Constants.HoursPerDay - 1 || Decode(_registers[Hd146818Constants.Minutes]) != Hd146818Constants.MinutesPerHour - 1) return;
        var month = Decode(_registers[Hd146818Constants.Month]);
        var day = Decode(_registers[Hd146818Constants.Day]);
        var seconds = Decode(_registers[Hd146818Constants.Seconds]);
        var leap = Decode(_registers[Hd146818Constants.Year]) % Hd146818Constants.LeapYearPeriod == 0;
        // Hitachi table 7: carry state following initialization is not an ideal Gregorian calendar.
        if (seconds == Hd146818Constants.SecondsPerMinute - 1)
        {
            if (day == Hd146818Constants.EarlyRolloverDay && !(month == Hd146818Constants.February && leap))
                _initialMonthLength = Hd146818Constants.EarlyRolloverDay;
            else if (day == Hd146818Constants.ThirtyDayMonthEnd && month is Hd146818Constants.April or Hd146818Constants.June or Hd146818Constants.September or Hd146818Constants.November)
                _initialMonthLength = Hd146818Constants.ThirtyDayMonthEnd + 1;
            else if (month == Hd146818Constants.February && day == Hd146818Constants.CommonFebruaryLastDay && !leap)
                _initialMonthLength = Hd146818Constants.LeapFebruaryLastDay;
        }
        else if (seconds == Hd146818Constants.SecondsPerMinute - 2 && month == Hd146818Constants.February && day == Hd146818Constants.CommonFebruaryLastDay && leap)
            _initialMonthLength = Hd146818Constants.CommonFebruaryLastDay;
    }
    private byte Encode(int value) => (_registers[Hd146818Constants.StatusB] & Hd146818Constants.BinaryData) != 0
        ? (byte)value : (byte)((value / 10 << 4) | value % 10);

    private int Decode(byte value) => (_registers[Hd146818Constants.StatusB] & Hd146818Constants.BinaryData) != 0
        ? value : (value >> 4) * 10 + (value & Hd146818Constants.LowNibble);

    private bool IncrementField(int address, int limit, int first = 0)
    {
        var value = Decode(_registers[address]) + 1;
        var carry = value >= limit;
        _registers[address] = Encode(carry ? first : value);
        return carry;
    }

    private void IncrementCalendar()
    {
        if (!IncrementField(Hd146818Constants.Seconds, Hd146818Constants.SecondsPerMinute)) return;
        if (!IncrementField(Hd146818Constants.Minutes, Hd146818Constants.MinutesPerHour)) return;
        if (ApplyDaylightSaving()) return;
        if ((_registers[Hd146818Constants.StatusB] & Hd146818Constants.TwentyFourHour) != 0)
        {
            if (!IncrementField(Hd146818Constants.Hours, Hd146818Constants.HoursPerDay)) return;
        }
        else
        {
            var hours = Decode((byte)(_registers[Hd146818Constants.Hours] & Hd146818Constants.SevenBits));
            var afternoon = (_registers[Hd146818Constants.Hours] & Hd146818Constants.Afternoon) != 0;
            if (++hours == Hd146818Constants.HoursPerHalfDay) afternoon = !afternoon;
            else if (hours > Hd146818Constants.HoursPerHalfDay) hours = 1;
            _registers[Hd146818Constants.Hours] = (byte)(Encode(hours) | (afternoon ? Hd146818Constants.Afternoon : 0));
            if (hours != Hd146818Constants.HoursPerHalfDay || afternoon) return;
        }
        IncrementField(Hd146818Constants.DayOfWeek, Hd146818Constants.DaysPerWeek + 1, 1);
        _autumnAdjustmentDone = false;
        var month = Decode(_registers[Hd146818Constants.Month]);
        var year = Decode(_registers[Hd146818Constants.Year]);
        // Invalid calendar bytes have no specified Gregorian interpretation. Never consult a host calendar.
        if (month < 1 || month > Hd146818Constants.MonthsPerYear) return;
        var days = Hd146818Constants.MonthDays[month - 1];
        if (month == Hd146818Constants.February && year % Hd146818Constants.LeapYearPeriod == 0) days++;
        days = _initialMonthLength ?? days;
        _initialMonthLength = null;
        if (!IncrementField(Hd146818Constants.Day, days + 1, 1)) return;
        if (!IncrementField(Hd146818Constants.Month, Hd146818Constants.MonthsPerYear + 1, 1)) return;
        IncrementField(Hd146818Constants.Year, Hd146818Constants.CenturyYears);
    }

    private bool ApplyDaylightSaving()
    {
        // DSE is explicitly prohibited for the A and X parts; it must not acquire Motorola behavior.
        if (Variant != Hd146818Variant.Hd146818 || (_registers[Hd146818Constants.StatusB] & Hd146818Constants.DaylightSaving) == 0
            || Decode(_registers[Hd146818Constants.DayOfWeek]) != Hd146818Constants.Sunday) return false;
        var month = Decode(_registers[Hd146818Constants.Month]);
        var day = Decode(_registers[Hd146818Constants.Day]);
        if (month is not (Hd146818Constants.April or Hd146818Constants.October) || day <= Hd146818Constants.ThirtyDayMonthEnd - Hd146818Constants.DaysPerWeek) return false;
        var hour = Decode((byte)(_registers[Hd146818Constants.Hours] & Hd146818Constants.SevenBits));
        var twentyFour = (_registers[Hd146818Constants.StatusB] & Hd146818Constants.TwentyFourHour) != 0;
        if (hour != 1 || !twentyFour && (_registers[Hd146818Constants.Hours] & Hd146818Constants.Afternoon) != 0) return false;
        if (month == Hd146818Constants.April)
        {
            _registers[Hd146818Constants.Hours] = Encode(3);
            return true;
        }
        if (_autumnAdjustmentDone) return false;
        _autumnAdjustmentDone = true;
        _registers[Hd146818Constants.Hours] = Encode(1);
        return true;
    }

    private bool AlarmMatches() => AlarmMatches(Hd146818Constants.Seconds, Hd146818Constants.SecondsAlarm)
        && AlarmMatches(Hd146818Constants.Minutes, Hd146818Constants.MinutesAlarm) && AlarmMatches(Hd146818Constants.Hours, Hd146818Constants.HoursAlarm);

    private bool AlarmMatches(int field, int alarm) => (_registers[alarm] & Hd146818Constants.AlarmDontCare) == Hd146818Constants.AlarmDontCare
        || _registers[alarm] == _registers[field];
}
