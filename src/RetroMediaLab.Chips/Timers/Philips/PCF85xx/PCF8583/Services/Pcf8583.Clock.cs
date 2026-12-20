using Pcf8583Constants = RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Constants.Pcf8583Constants;

namespace RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Services;

public sealed partial class Pcf8583
:RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Interfaces.IPcf8583{
    private void SetTime(DateTime time)
    {
        _memory[Pcf8583Constants.Hundredths] = Bcd(time.Millisecond / Pcf8583Constants.BcdRadix);
        _memory[Pcf8583Constants.Seconds] = Bcd(time.Second);
        _memory[Pcf8583Constants.Minutes] = Bcd(time.Minute);
        _memory[Pcf8583Constants.Hours] = Bcd(time.Hour);
        _memory[Pcf8583Constants.Date] = (byte)(((time.Year & Pcf8583Constants.YearMask) << Pcf8583Constants.YearShift) | Bcd(time.Day));
        _memory[Pcf8583Constants.Month] = (byte)(((int)time.DayOfWeek << Pcf8583Constants.WeekdayShift) | Bcd(time.Month));
    }

    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        if ((_memory[Pcf8583Constants.Control] & (Pcf8583Constants.Stop | Pcf8583Constants.FunctionMask)) != 0) return;
        _fraction += (long)ticks * Pcf8583Constants.HundredthsPerSecond;
        while (_fraction >= _ticksPerSecond)
        {
            _fraction -= _ticksPerSecond;
            CountHundredth();
        }
    }

    /// <summary>Entrée OSCI pour les modes référence 50 Hz et compteur d'événements.</summary>
    public void ExternalClockPulse()
    {
        if ((_memory[Pcf8583Constants.Control] & Pcf8583Constants.Stop) != 0) return;
        switch (_memory[Pcf8583Constants.Control] & Pcf8583Constants.FunctionMask)
        {
            case Pcf8583Constants.FiftyHertzMode:
                CountHundredth();
                CountHundredth();
                break;
            case Pcf8583Constants.EventMode:
                CountEvent();
                break;
        }
    }

    private void CountHundredth()
    {
        var second = IncrementBcd(Pcf8583Constants.Hundredths, Pcf8583Constants.HundredthsPerSecond);
        var minute = second && IncrementBcd(Pcf8583Constants.Seconds, Pcf8583Constants.SecondsPerMinute);
        var hour = minute && IncrementBcd(Pcf8583Constants.Minutes, Pcf8583Constants.MinutesPerHour);
        var day = hour && IncrementHours();
        if (day) IncrementDate();
        if ((_memory[Pcf8583Constants.Control] & Pcf8583Constants.EnableAlarm) == 0)
        {
            _memory[Pcf8583Constants.Control] = (byte)((_memory[Pcf8583Constants.Control] & ~(Pcf8583Constants.AlarmFlag | Pcf8583Constants.TimerFlag))
                | (FromBcd(_memory[Pcf8583Constants.Hundredths]) >= Pcf8583Constants.HalfSecond ? Pcf8583Constants.TimerFlag : 0)
                | (FromBcd(_memory[Pcf8583Constants.Seconds]) >= Pcf8583Constants.SecondsPerMinute / 2 ? Pcf8583Constants.AlarmFlag : 0));
            if (day) IncrementBcd(Pcf8583Constants.Timer, Pcf8583Constants.HundredthsPerSecond);
            return;
        }
        var timerMode = _memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.TimerModeMask;
        var timerTick = timerMode == Pcf8583Constants.TimerHundredths || timerMode == Pcf8583Constants.TimerSeconds && second
            || timerMode == Pcf8583Constants.TimerMinutes && minute || timerMode == Pcf8583Constants.TimerHours && hour
            || timerMode == Pcf8583Constants.TimerDays && day;
        if (timerTick) CountTimer();
        CheckClockAlarm();
    }

    private void CountEvent()
    {
        var hundreds = IncrementBcd(Pcf8583Constants.Hundredths, Pcf8583Constants.HundredthsPerSecond);
        var tenThousands = hundreds && IncrementBcd(Pcf8583Constants.Seconds, Pcf8583Constants.HundredthsPerSecond);
        var millions = tenThousands && IncrementBcd(Pcf8583Constants.Minutes, Pcf8583Constants.HundredthsPerSecond);
        if ((_memory[Pcf8583Constants.Control] & Pcf8583Constants.EnableAlarm) == 0)
        {
            if (millions) IncrementBcd(Pcf8583Constants.Timer, Pcf8583Constants.HundredthsPerSecond);
            return;
        }
        var mode = _memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.TimerModeMask;
        if (mode == Pcf8583Constants.EventTimerUnits || mode == Pcf8583Constants.EventTimerHundreds && hundreds
            || mode == Pcf8583Constants.EventTimerTenThousands && tenThousands || mode == Pcf8583Constants.EventTimerMillions && millions)
            CountTimer();
        if ((_memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.ClockAlarmMask) != Pcf8583Constants.EventAlarm) return;
        for (var address = Pcf8583Constants.Hundredths; address <= Pcf8583Constants.Minutes; address++)
            if (_memory[address] != _memory[address + Pcf8583Constants.AlarmControl]) return;
        _memory[Pcf8583Constants.Control] |= Pcf8583Constants.AlarmFlag;
    }

    private void CountTimer()
    {
        if (IncrementBcd(Pcf8583Constants.Timer, Pcf8583Constants.HundredthsPerSecond)) _memory[Pcf8583Constants.Control] |= Pcf8583Constants.TimerFlag;
        if ((_memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.TimerAlarmEnable) != 0 && _memory[Pcf8583Constants.Timer] == _memory[Pcf8583Constants.AlarmTimer])
            _memory[Pcf8583Constants.Control] |= Pcf8583Constants.AlarmFlag;
    }

    private bool IncrementBcd(int address, int limit)
    {
        var next = FromBcd(_memory[address]) + 1;
        var overflow = next >= limit;
        _memory[address] = Bcd(overflow ? 0 : next);
        return overflow;
    }

    private bool IncrementHours()
    {
        var flags = _memory[Pcf8583Constants.Hours] & ~Pcf8583Constants.HourMask;
        var hour = FromBcd((byte)(_memory[Pcf8583Constants.Hours] & Pcf8583Constants.HourMask)) + 1;
        if ((flags & Pcf8583Constants.TwelveHourMode) == 0)
        {
            var overflow = hour >= Pcf8583Constants.HoursPerDay;
            _memory[Pcf8583Constants.Hours] = (byte)(flags | Bcd(overflow ? 0 : hour));
            return overflow;
        }
        var midnight = hour == Pcf8583Constants.TwelveHourCycle && (flags & Pcf8583Constants.Afternoon) != 0;
        if (hour == Pcf8583Constants.TwelveHourCycle) flags ^= Pcf8583Constants.Afternoon;
        if (hour > Pcf8583Constants.TwelveHourCycle) hour = 1;
        _memory[Pcf8583Constants.Hours] = (byte)(flags | Bcd(hour));
        return midnight;
    }

    private void IncrementDate()
    {
        var year = _memory[Pcf8583Constants.Date] >> Pcf8583Constants.YearShift;
        var month = Math.Clamp(FromBcd((byte)(_memory[Pcf8583Constants.Month] & Pcf8583Constants.MonthMask)), 1, Pcf8583Constants.MonthsPerYear);
        var date = FromBcd((byte)(_memory[Pcf8583Constants.Date] & Pcf8583Constants.DateMask)) + 1;
        var weekday = ((_memory[Pcf8583Constants.Month] >> Pcf8583Constants.WeekdayShift) + 1) % Pcf8583Constants.Weekdays;
        if (date > DateTime.DaysInMonth(Pcf8583Constants.BaseYear + year, month))
        {
            date = 1;
            if (++month > Pcf8583Constants.MonthsPerYear) { month = 1; year = (year + 1) & Pcf8583Constants.YearMask; }
        }
        _memory[Pcf8583Constants.Date] = (byte)((year << Pcf8583Constants.YearShift) | Bcd(date));
        _memory[Pcf8583Constants.Month] = (byte)((weekday << Pcf8583Constants.WeekdayShift) | Bcd(month));
    }

    private void CheckClockAlarm()
    {
        var mode = _memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.ClockAlarmMask;
        if (mode == 0) return;
        for (var address = Pcf8583Constants.Hundredths; address <= Pcf8583Constants.Hours; address++)
            if (_memory[address] != _memory[address + Pcf8583Constants.AlarmControl]) return;
        if (mode == Pcf8583Constants.WeekdayAlarm && (_memory[Pcf8583Constants.AlarmControl + Pcf8583Constants.Month] & (1 << (_memory[Pcf8583Constants.Month] >> Pcf8583Constants.WeekdayShift))) == 0) return;
        if (mode == Pcf8583Constants.DatedAlarm && ((_memory[Pcf8583Constants.Date] & Pcf8583Constants.DateMask) != (_memory[Pcf8583Constants.Date + Pcf8583Constants.AlarmControl] & Pcf8583Constants.DateMask)
            || (_memory[Pcf8583Constants.Month] & Pcf8583Constants.MonthMask) != (_memory[Pcf8583Constants.Month + Pcf8583Constants.AlarmControl] & Pcf8583Constants.MonthMask))) return;
        _memory[Pcf8583Constants.Control] |= Pcf8583Constants.AlarmFlag;
    }

    public bool InterruptLow => (_memory[Pcf8583Constants.Control] & Pcf8583Constants.EnableAlarm) == 0
        ? (_memory[Pcf8583Constants.Control] & Pcf8583Constants.FunctionMask) != Pcf8583Constants.EventMode && FromBcd(_memory[Pcf8583Constants.Hundredths]) >= Pcf8583Constants.HalfSecond
        : (_memory[Pcf8583Constants.Control] & Pcf8583Constants.AlarmFlag) != 0 && (_memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.AlarmInterruptEnable) != 0
            || (_memory[Pcf8583Constants.Control] & Pcf8583Constants.TimerFlag) != 0 && (_memory[Pcf8583Constants.AlarmControl] & Pcf8583Constants.TimerInterruptEnable) != 0;

    private static byte Bcd(int value) => (byte)((value / Pcf8583Constants.BcdRadix << Pcf8583Constants.BcdShift) | value % Pcf8583Constants.BcdRadix);
    private static int FromBcd(byte value) => (value >> Pcf8583Constants.BcdShift) * Pcf8583Constants.BcdRadix + (value & Pcf8583Constants.BcdDigitMask);
}
