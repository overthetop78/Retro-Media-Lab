using Timer80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Timer80186Constants;
using Dma80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Dma80186Constants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed class TimerChannel
    {
        public ushort Count;
        public ushort MaximumA;
        public ushort MaximumB;
        public ushort Control;
        public bool Input;
        public bool Triggered;
        public bool Output = true;
        public int OutputDelay;
        public bool PendingOutput;
        public bool ReturnPulse;
    }

    private readonly TimerChannel[] _timers = [new(), new(), new()];
    private int _timerClockPhase;
    private int _timerActiveMask;
    private bool _timerDmaRequest;
    public Action<int, bool>? TimerOutputChanged { get; set; }
    public bool TimerOutput(int timer) => _timers[timer].Output;

    private void ResetTimers()
    {
        _timerClockPhase = _timerActiveMask = 0;
        _timerDmaRequest = false;
        for (var timer = 0; timer < Timer80186Constants.Count; timer++)
        {
            var channel = _timers[timer];
            channel.Count = channel.MaximumA = channel.MaximumB = 0;
            channel.Control = timer < Timer80186Constants.ExternalCount ? Timer80186Constants.Alternate : (ushort)0;
            channel.Triggered = false;
            channel.OutputDelay = 0;
            SetTimerOutput(timer, true);
        }
    }

    public void SetTimerInput(int timer, bool asserted)
    {
        var channel = _timers[timer];
        var rising = asserted && !channel.Input;
        channel.Input = asserted;
        if (!rising || (channel.Control & Timer80186Constants.Enabled) == 0) return;
        if ((channel.Control & Timer80186Constants.ExternalClock) != 0) IncrementTimer(timer);
        else if ((channel.Control & Timer80186Constants.Retrigger) != 0)
        {
            channel.Count = 0;
            channel.Triggered = true;
        }
    }

    private ushort ReadTimerRegister(int offset)
    {
        var timer = (offset - Timer80186Constants.RegisterBase) / Timer80186Constants.RegisterStride;
        var channel = _timers[timer];
        return ((offset - Timer80186Constants.RegisterBase) % Timer80186Constants.RegisterStride) switch
        {
            Timer80186Constants.CounterRegister => channel.Count,
            Timer80186Constants.MaximumARegister => channel.MaximumA,
            Timer80186Constants.MaximumBRegister => timer < Timer80186Constants.ExternalCount ? channel.MaximumB : (ushort)0,
            Timer80186Constants.ControlRegister => channel.Control,
            _ => 0
        };
    }

    private void WriteTimerRegister(int offset, ushort value)
    {
        var timer = (offset - Timer80186Constants.RegisterBase) / Timer80186Constants.RegisterStride;
        var channel = _timers[timer];
        switch ((offset - Timer80186Constants.RegisterBase) % Timer80186Constants.RegisterStride)
        {
            case Timer80186Constants.CounterRegister: channel.Count = value; break;
            case Timer80186Constants.MaximumARegister: channel.MaximumA = value; break;
            case Timer80186Constants.MaximumBRegister:
                if (timer < Timer80186Constants.ExternalCount) channel.MaximumB = value;
                break;
            case Timer80186Constants.ControlRegister:
                var previous = channel.Control;
                var preserved = timer == Timer80186Constants.PrescalerTimer ? Timer80186Constants.Timer2PreservedBits : Timer80186Constants.PreservedBits;
                value = (ushort)((value & ~preserved) | (previous & preserved));
                if ((value & Timer80186Constants.ChangeEnable) == 0) value = (ushort)((value & ~Timer80186Constants.Enabled) | (previous & Timer80186Constants.Enabled));
                value &= unchecked((ushort)~Timer80186Constants.ChangeEnable);
                if ((value & Timer80186Constants.Alternate) == 0) value &= unchecked((ushort)~Timer80186Constants.RegisterInUse);
                channel.Control = value;
                if ((previous & Timer80186Constants.Enabled) == 0 && (value & Timer80186Constants.Enabled) != 0) channel.Triggered = false;
                if ((value & Timer80186Constants.Enabled) != 0) _timerActiveMask |= 1 << timer;
                else _timerActiveMask &= ~(1 << timer);
                if (timer < Timer80186Constants.ExternalCount && (value & Timer80186Constants.Alternate) != 0)
                {
                    channel.OutputDelay = 0;
                    SetTimerOutput(timer, (value & Timer80186Constants.RegisterInUse) == 0);
                }
                break;
        }
    }

    private void SetTimerOutput(int timer, bool level)
    {
        var channel = _timers[timer];
        if (channel.Output == level) return;
        channel.Output = level;
        if (timer < Timer80186Constants.ExternalCount) TimerOutputChanged?.Invoke(timer, level);
    }

    private bool TimerGateOpen(int timer)
    {
        if (timer == Timer80186Constants.PrescalerTimer) return true;
        var channel = _timers[timer];
        return (channel.Control & Timer80186Constants.Retrigger) != 0 ? channel.Triggered : channel.Input;
    }

    private void IncrementTimer(int timer)
    {
        var channel = _timers[timer];
        channel.Count++;
        var maximum = (channel.Control & Timer80186Constants.RegisterInUse) != 0 ? channel.MaximumB : channel.MaximumA;
        if (channel.Count != maximum) return;
        channel.Count = 0;
        channel.Control |= Timer80186Constants.MaximumReached;
        if ((channel.Control & Timer80186Constants.InterruptEnabled) != 0) _interruptStatus |= (ushort)(1 << timer);
        if (timer == Timer80186Constants.PrescalerTimer)
        {
            if (((_dma[0].Control | _dma[1].Control) & Dma80186Constants.TimerRequest) != 0) _timerDmaRequest = true;
            for (var prescaled = 0; prescaled < Timer80186Constants.ExternalCount; prescaled++)
            {
                var control = _timers[prescaled].Control;
                if ((control & (Timer80186Constants.Enabled | Timer80186Constants.ExternalClock | Timer80186Constants.Prescaled)) == (Timer80186Constants.Enabled | Timer80186Constants.Prescaled) && TimerGateOpen(prescaled))
                    IncrementTimer(prescaled);
            }
        }
        else
        {
            channel.OutputDelay = Timer80186Constants.PulseDelay;
            channel.PendingOutput = (channel.Control & (Timer80186Constants.Alternate | Timer80186Constants.RegisterInUse)) == (Timer80186Constants.Alternate | Timer80186Constants.RegisterInUse);
            channel.ReturnPulse = (channel.Control & Timer80186Constants.Alternate) == 0;
        }
        if ((channel.Control & Timer80186Constants.Continuous) != 0 || (channel.Control & (Timer80186Constants.Alternate | Timer80186Constants.RegisterInUse)) == Timer80186Constants.Alternate)
        {
            if ((channel.Control & Timer80186Constants.Alternate) != 0) channel.Control ^= Timer80186Constants.RegisterInUse;
        }
        else
        {
            channel.Control &= unchecked((ushort)~(Timer80186Constants.Enabled | Timer80186Constants.RegisterInUse));
            _timerActiveMask &= ~(1 << timer);
            channel.Triggered = false;
        }
    }

    private void AdvanceTimers(long clocks)
    {
        while (clocks > 0)
        {
            var delay = Timer80186Constants.ClockDivider - _timerClockPhase;
            var pendingOutput = false;
            for (var timer = 0; timer < Timer80186Constants.ExternalCount; timer++)
            {
                var outputDelay = _timers[timer].OutputDelay;
                if (outputDelay == 0) continue;
                pendingOutput = true;
                delay = Math.Min(delay, outputDelay);
            }
            if (_timerActiveMask == 0 && !pendingOutput)
            {
                _timerClockPhase = (int)((_timerClockPhase + clocks) % Timer80186Constants.ClockDivider);
                return;
            }
            var elapsed = (int)Math.Min(clocks, delay);
            clocks -= elapsed;
            _timerClockPhase += elapsed;
            for (var timer = 0; timer < Timer80186Constants.ExternalCount; timer++)
            {
                var channel = _timers[timer];
                if (channel.OutputDelay == 0) continue;
                channel.OutputDelay -= elapsed;
                if (channel.OutputDelay != 0) continue;
                SetTimerOutput(timer, channel.PendingOutput);
                if (channel.ReturnPulse)
                {
                    channel.ReturnPulse = false;
                    channel.PendingOutput = true;
                    channel.OutputDelay = Timer80186Constants.PulseDelay;
                }
            }
            if (_timerClockPhase != Timer80186Constants.ClockDivider) continue;
            _timerClockPhase = 0;
            for (var timer = 0; timer < Timer80186Constants.Count; timer++)
            {
                var control = _timers[timer].Control;
                if ((control & Timer80186Constants.Enabled) == 0 || (control & Timer80186Constants.ExternalClock) != 0 ||
                    timer < Timer80186Constants.ExternalCount && (control & Timer80186Constants.Prescaled) != 0 || !TimerGateOpen(timer)) continue;
                IncrementTimer(timer);
            }
        }
    }
}
