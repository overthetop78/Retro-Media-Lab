using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _useCoalescedLatchedTimerEvents = true;

    /// <summary>Skip FRT wakeups that cannot change a latched flag. Select on the owner outside Execute.</summary>
    public bool UseCoalescedLatchedTimerEvents
    {
        get => _useCoalescedLatchedTimerEvents;
        set
        {
            if (value == _useCoalescedLatchedTimerEvents) return;
            Cpu.SynchronizeBusClock(); SynchronizePeripherals();
            _useCoalescedLatchedTimerEvents = value;
            SchedulePeripheralEvent(); Cpu.SynchronizeBusClock();
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void AdvanceFreeRunningTimer(int cycles)
    {
        if (TimerModuleStopped) return;
        int select = _io[Sh7095Constants.FrtControlRegister] & 3;
        if (select == 3) return;
        int shift = 3 + (select << 1);
        uint elapsed = (uint)_frtRemainder + (uint)cycles;
        int steps = (int)(elapsed >> shift);
        _frtRemainder = (int)(elapsed & ((1u << shift) - 1));
        if (steps != 0) AdvanceFreeRunningTimerSteps(steps);
    }

    private static int FrtDistance(int counter, int target)
    {
        int distance = (target - counter) & 0xffff;
        return distance == 0 ? 65536 : distance;
    }

    private void AdvanceFreeRunningTimerSteps(int steps)
    {
        int counter = (_io[0x12] << 8) | _io[0x13];
        byte flags = _io[0x11];
        if ((flags & 0x0e) == 0x0e)
        {
            byte outputs = _io[0x17];
            if (_timerOutputA == ((outputs & 2) != 0) && _timerOutputB == ((outputs & 1) != 0))
            {
                if ((flags & 1) != 0 && _ocra != 0)
                {
                    int distance = FrtDistance(counter, _ocra);
                    counter = steps >= distance ? (steps - distance) % _ocra : counter + steps;
                }
                else counter += steps;
                _io[0x12] = (byte)(counter >> 8); _io[0x13] = (byte)counter;
                return;
            }
        }
        int a = FrtDistance(counter, _ocra), b = FrtDistance(counter, _ocrb), overflow = 65536 - counter;
        if (steps < a && steps < b && steps < overflow)
        {
            counter += steps;
            _io[0x12] = (byte)(counter >> 8); _io[0x13] = (byte)counter;
            return;
        }
        bool clear = (_io[0x11] & 1) != 0 && _ocra != 0;
        int beforeClear = clear ? Math.Min(steps, a) : steps;
        if (beforeClear >= overflow) _io[0x11] |= 2;
        bool matchB = beforeClear >= b || (clear && steps >= a && _ocrb > 0 && _ocrb <= _ocra && steps - a >= _ocrb);
        if (matchB) _io[0x11] |= 4;
        if (steps >= a) _io[0x11] |= 8;
        counter = clear && steps >= a ? (steps - a) % _ocra : counter + steps;
        _io[0x12] = (byte)(counter >> 8); _io[0x13] = (byte)counter;
        uint generation = _signalGeneration;
        if (steps >= a) PublishTimerOutput(true, (_io[0x17] & 2) != 0);
        if (generation != _signalGeneration) return;
        if (matchB) PublishTimerOutput(false, (_io[0x17] & 1) != 0);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private ulong NextFreeRunningTimerEvent(ulong next)
    {
        if (TimerModuleStopped) return next;
        int select = _io[Sh7095Constants.FrtControlRegister] & 3;
        if (select == 3) return next;
        int shift = 3 + (select << 1);
        int counter = _io[0x12] << 8 | _io[0x13];
        int a = FrtDistance(counter, _ocra), b = FrtDistance(counter, _ocrb);
        int overflow = 65536 - counter;
        int steps;
        if (!_useCoalescedLatchedTimerEvents)
        {
            steps = Math.Min(overflow, Math.Min(a, b));
        }
        else
        {
            byte flags = _io[0x11], outputs = _io[0x17];
            bool needA = (flags & 8) == 0 || _timerOutputA != ((outputs & 2) != 0);
            bool needB = (flags & 4) == 0 || _timerOutputB != ((outputs & 1) != 0);
            bool needOverflow = (flags & 2) == 0;
            bool clearOnA = (flags & 1) != 0 && _ocra != 0;
            steps = 65536;
            if (needA) steps = Math.Min(steps, a);
            if (!clearOnA)
            {
                if (needB) steps = Math.Min(steps, b);
                if (needOverflow) steps = Math.Min(steps, overflow);
            }
            else
            {
                if (needB)
                {
                    if (b <= a) steps = Math.Min(steps, b);
                    else if (_ocrb != 0 && _ocrb <= _ocra) steps = Math.Min(steps, a + _ocrb);
                }
                if (needOverflow && overflow <= a) steps = Math.Min(steps, overflow);
            }
        }
        return Math.Min(next, Ticks + (ulong)((steps << shift) - _frtRemainder));
    }
}
