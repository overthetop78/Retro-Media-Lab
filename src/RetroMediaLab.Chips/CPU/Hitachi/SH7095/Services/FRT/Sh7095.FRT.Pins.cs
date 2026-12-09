namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _timerClockInput, _timerCaptureInput, _timerOutputA, _timerOutputB;
    private uint _signalGeneration;
    public bool TimerOutputA => _timerOutputA;
    public bool TimerOutputB => _timerOutputB;
    public Action<bool>? TimerOutputAChanged { get; set; }
    public Action<bool>? TimerOutputBChanged { get; set; }

    public void SetTimerClockInput(bool level)
    {
        if (level == _timerClockInput) return;
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) return;
        SynchronizePeripherals();
        if (generation != _signalGeneration) return;
        bool rising = !_timerClockInput && level; _timerClockInput = level;
        if (TimerModuleStopped || !rising || (_io[0x16] & 3) != 3) return;
        AdvanceFreeRunningTimerSteps(1);
        if (generation != _signalGeneration) return;
        UpdateInterrupt(); SchedulePeripheralEvent();
    }

    public void SetTimerCaptureInput(bool level)
    {
        if (level == _timerCaptureInput) return;
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) return;
        SynchronizePeripherals();
        if (generation != _signalGeneration) return;
        _timerCaptureInput = level;
        if (!TimerModuleStopped && level == ((_io[0x16] & 0x80) != 0)) LatchTimerCapture();
    }

    private void PublishTimerOutput(bool a, bool level)
    {
        if (a)
        {
            if (_timerOutputA == level) return;
            _timerOutputA = level; TimerOutputAChanged?.Invoke(level);
        }
        else
        {
            if (_timerOutputB == level) return;
            _timerOutputB = level; TimerOutputBChanged?.Invoke(level);
        }
    }
}
