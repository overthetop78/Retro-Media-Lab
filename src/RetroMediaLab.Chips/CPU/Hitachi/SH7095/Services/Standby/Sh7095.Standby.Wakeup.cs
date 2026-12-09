using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void BeginStandbyWakeup()
    {
        if (!InStandby || _standbyWakeDeadline != 0) return;
        BeginClockPauseWakeup();
        _powerState = Sh7095PowerState.Stabilizing;
        ulong start = Math.Max(Ticks, _standbyNmiEligibleAt);
        _standbyWakeDeadline = start + (ulong)(((256 - _io[0x81]) << GetWatchdogShift(_io[0x80])) - _wdtRemainder);
    }

    private void AdvanceStandbyClocks(int cycles)
    {
        if (_standbyWakeDeadline == 0) return;
        ulong previous = Ticks - (uint)cycles;
        ulong start = Math.Max(previous, _standbyNmiEligibleAt);
        if (Ticks > start)
        {
            int shift = GetWatchdogShift(_io[0x80]);
            ulong elapsed = (ulong)_wdtRemainder + Ticks - start;
            _io[0x81] = (byte)(_io[0x81] + (elapsed >> shift));
            _wdtRemainder = (int)(elapsed & ((1UL << shift) - 1));
        }
        if (Ticks < _standbyWakeDeadline) return;
        _standbyWakeDeadline = _standbyNmiEligibleAt = 0;
        _powerState = Sh7095PowerState.Running;
        UpdateInterrupt();
        SchedulePeripheralEvent();
        CompleteClockPauseWakeup();
    }
}
