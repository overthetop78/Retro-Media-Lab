using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _clockPauseRequest = true;
    public bool ClockPauseRequest => _clockPauseRequest;
    public bool ClockPauseAcknowledge => _clockState == Sh7095ClockState.Running;
    public Action<bool>? ClockPauseAcknowledgeChanged { get; set; }

    /// <summary>CKPREQ pin level, active low. The documented sequence requires standby with TME=0.</summary>
    public void SetClockPauseRequest(bool high)
    {
        if (_clockPauseRequest == high) return;
        uint generation = _signalGeneration;
        Cpu.SynchronizeBusClock();
        if (generation != _signalGeneration) return;
        SynchronizePeripherals();
        if (generation != _signalGeneration || _clockPauseRequest == high) return;
        _clockPauseRequest = high;
        if (high || _clockState != Sh7095ClockState.Running
            || _powerState != Sh7095PowerState.Standby || (_io[0x80] & 0x20) != 0) return;
        _clockState = Sh7095ClockState.Paused;
        ClockPauseAcknowledgeChanged?.Invoke(false);
    }
}
