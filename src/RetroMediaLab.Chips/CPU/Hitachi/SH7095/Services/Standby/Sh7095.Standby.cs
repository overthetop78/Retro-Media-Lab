using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private Sh7095PowerState _powerState;
    private ulong _standbyWakeDeadline, _standbyNmiEligibleAt;
    public Sh7095PowerState PowerState => _powerState;
    private bool InStandby => _powerState is Sh7095PowerState.Standby or Sh7095PowerState.Stabilizing;

    private void EnterSleepInstruction()
    {
        SynchronizePeripherals();
        if ((_io[0x91] & 0x80) == 0)
        {
            _powerState = Sh7095PowerState.Sleep;
            return;
        }
        _powerState = Sh7095PowerState.Standby;
        // SLEEP consumes three clocks; NMI cannot be accepted during its first five (14.4.1).
        _standbyNmiEligibleAt = Ticks + 2;
        _standbyWakeDeadline = 0;
        SetIo32(0x18c, 0); SetIo32(0x19c, 0); SetIo32(0x1b0, 0);
        _dmaStatusRead = _dmaTransferEndRead = _dreqEdgePending = _dreqEdgeBurst = 0; _dmaTransaction = default; _dmaAccess = Sh7095DmaAccess.Internal; _dmaBurstOwned = _dmaCycleStealPriority = false;
        _io[0x80] &= 7; _io[0x80] |= 0x18; _io[0x83] = 0x1f;
        _watchdogReleaseAt = 0; _watchdogOverflowRead = _watchdogResetRead = false;
        _wdtRemainder = 0;
        uint generation = _signalGeneration;
        ResetDackPins();
        if (generation != _signalGeneration) return;
        ResetStoppedTimer();
        if (generation != _signalGeneration) return;
        ResetStoppedSerial();
        if (generation != _signalGeneration) return;
        if (_nmiPending) BeginStandbyWakeup();
        UpdateInterrupt(); SchedulePeripheralEvent();
    }

    internal readonly partial struct CpuBus : ISh2PowerControlBus
    {
        public bool CanResumeExecution => !owner.InStandby;
        public void EnterSleepInstruction()
        {
            owner.EnterSleepInstruction();
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
        }
    }
}
