using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _useCoalescedLatchedTimerEvents;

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
        int select = _io[C.FrtControlRegister] & 3;
        if (select == 3) return;
        int shift = 3 + (select << 1);
        uint elapsed = (uint)_frtRemainder + (uint)cycles;
        int steps = (int)(elapsed >> shift);
        _frtRemainder = (int)(elapsed & ((1u << shift) - 1));
        if (steps != 0) AdvanceFreeRunningTimerSteps(steps);
    }

    private void AdvanceFreeRunningTimerSteps(int steps)
    {
        int counter = (_io[0x12] << 8) | _io[0x13];
        int Distance(int target) { int distance = (target - counter) & 65535; return distance == 0 ? 65536 : distance; }
        int a = Distance(_ocra), b = Distance(_ocrb), overflow = 65536 - counter;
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
        int select = _io[C.FrtControlRegister] & 3;
        if (select != 3)
        {
            int shift = 3 + (select << 1);
            int counter = _io[0x12] << 8 | _io[0x13];
            int a = (_ocra - counter) & 65535, b = (_ocrb - counter) & 65535;
            int steps = Math.Min(65536 - counter, Math.Min(a == 0 ? 65536 : a, b == 0 ? 65536 : b));
            // No flag transition or interrupt update can result while all three
            // periodic flags remain latched. Register reads/writes and state
            // capture materialize the counter. Keep one full-period checkpoint
            // so deferred elapsed-clock arithmetic stays bounded.
            if (_useCoalescedLatchedTimerEvents && (_io[0x11] & 0x0e) == 0x0e
                && _timerOutputA == ((_io[0x17] & 2) != 0) && _timerOutputB == ((_io[0x17] & 1) != 0)) steps = 65536;
            next = Math.Min(next, Ticks + (ulong)((steps << shift) - _frtRemainder));
        }
        return next;
    }
}
