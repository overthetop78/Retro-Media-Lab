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
        Cpu.SynchronizeBusClock(); SynchronizePeripherals();
        bool rising = !_timerClockInput && level; _timerClockInput = level;
        if (TimerModuleStopped || !rising || (_io[0x16] & 3) != 3) return;
        uint generation = _signalGeneration;
        AdvanceFreeRunningTimerSteps(1);
        if (generation != _signalGeneration) return;
        UpdateInterrupt(); SchedulePeripheralEvent();
    }

    public void SetTimerCaptureInput(bool level)
    {
        if (level == _timerCaptureInput) return;
        Cpu.SynchronizeBusClock(); SynchronizePeripherals();
        _timerCaptureInput = level;
        if (!TimerModuleStopped && level == ((_io[0x16] & 0x80) != 0)) CaptureTimerInput();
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
