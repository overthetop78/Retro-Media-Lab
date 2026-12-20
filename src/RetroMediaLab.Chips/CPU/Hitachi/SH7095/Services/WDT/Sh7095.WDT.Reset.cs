using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _watchdogInternalResetUntil;
    private uint _watchdogResetGeneration;
    private bool _executingCpu, _watchdogCpuResetDue;
    private Sh7095ResetType _watchdogCpuResetType;

    public bool WatchdogInternalResetActive => _watchdogInternalResetUntil != 0;

    private void AdvanceWatchdogInternalReset()
    {
        uint generation = _signalGeneration;
        AdvanceWatchdog(0); // WDTOVF releases after 128 clocks, independently of the 512-clock reset.
        if (generation != _signalGeneration) return;
        if (Ticks < _watchdogInternalResetUntil) return;
        _watchdogInternalResetUntil = 0;
        _watchdogCpuResetType = (_io[Sh7095Constants.WatchdogResetControlRegister] & Sh7095Constants.WatchdogResetSelect) != 0
            ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn;
        _watchdogCpuResetDue = true;
        SchedulePeripheralEvent(); // Reset-vector reads can themselves advance a physical bus.
        CompleteWatchdogCpuReset();
    }

    private void CompleteWatchdogCpuReset()
    {
        // Never overwrite an interpreter/native frame while its current bus transaction is unwinding.
        if (!_watchdogCpuResetDue || _executingCpu || _pendingBusReset != 0) return;
        _watchdogCpuResetDue = false;
        Cpu.Reset(_watchdogCpuResetType == Sh7095ResetType.Manual, Ticks);
        UpdateInterrupt();
        Cpu.SynchronizeBusClock();
    }
}
