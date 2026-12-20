using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void Reset(bool warm = false) => Reset(warm ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);

    public void Reset(Sh7095ResetType type)
    {
        if (type is not (Sh7095ResetType.PowerOn or Sh7095ResetType.Manual))
            throw new ArgumentOutOfRangeException(nameof(type));
        ResetCore(type);
    }

    private void ResetCore(Sh7095ResetType type, Sh7095ResetOrigin origin = Sh7095ResetOrigin.External)
    {
        if (type == Sh7095ResetType.Manual && _physicalBus is not null
            && _busTransaction.Phase is not (Sh7095BscPhase.Idle or Sh7095BscPhase.AwaitingBus))
        {
            // 4.2.3 / 7.11.1: a manual reset never truncates an executing bus access.
            _pendingBusReset = origin == Sh7095ResetOrigin.Watchdog ? (byte)2 : (byte)1;
            if (origin == Sh7095ResetOrigin.Watchdog)
            {
                _watchdogCpuResetDue = false;
                _watchdogInternalResetUntil = Ticks + Sh7095Constants.WatchdogInternalResetCycles;
            }
            return;
        }
        _pendingBusReset = 0;
        bool watchdog = origin == Sh7095ResetOrigin.Watchdog;
        ulong watchdogDeadline = _watchdogInternalResetUntil;
        bool watchdogExpired = watchdog && _watchdogCpuResetDue;
        byte resetControl = _io[0x83]; bool resetRead = _watchdogResetRead;
        if (type == Sh7095ResetType.Manual && !WatchdogInternalResetActive && !InStandby)
            AdvanceRefreshTimer(checked((int)(Ticks - _peripheralTicks)));
        bool oldA = _timerOutputA, oldB = _timerOutputB, oldWatchdog = _watchdogReleaseAt != 0, oldTx = _serialTxOutput;
        bool oldClockAcknowledge = ClockPauseAcknowledge;
        uint generation = ++_signalGeneration;
        ResetDackPins();
        if (generation != _signalGeneration) return;
        ResetSerialState();
        _timerOutputA = _timerOutputB = false;
        if (!watchdog) _watchdogReleaseAt = 0;
        ResetCodeTracking();
        _fetchMapVersion++;
        _powerState = Sh7095PowerState.Running; _standbyWakeDeadline = _standbyNmiEligibleAt = 0;
        ResetClockGenerator();
        _divisionCompletesAt = 0; _divisionQuotient = _divisionRemainder = 0; _divisionOverflow = false;
        ResetRegisters(type);
        RefreshUbcEnabled();
        if (type == Sh7095ResetType.PowerOn) { _ubcSequenceMatched = _ubcPending = false; _ubcAfterInstruction = 0; }
        _externalIrlInputs = _resolvedExternalInterrupt = false;
        _nmiPending = false; _dmaStatusRead = _dmaTransferEndRead = _dreqEdgePending = _dreqEdgeBurst = 0; _dmaTransaction = default; _dmaAccess = Sh7095DmaAccess.Internal; _dmaBurstOwned = _dmaCycleStealPriority = false;
        if (watchdog) { _io[0x83] = resetControl; _watchdogResetRead = resetRead; }
        Array.Clear(_valid); Array.Clear(_cache); Array.Clear(_lru); Array.Clear(_tags);
        if (!watchdog) Array.Clear(_dreq);
        Array.Clear(_codeVersions);
        _ocra = _ocrb = 0xffff; _frtRemainder = _wdtRemainder = 0;
        if (!watchdog) _externalLevel = _externalVector = 0;
        if (type == Sh7095ResetType.PowerOn && !watchdog) Ticks = 0;
        _serialReady = 0; _peripheralTicks = Ticks; _nextPeripheralEvent = ulong.MaxValue;
        // DMAOR table and figure 9.5 select channel 1; the contrary sentence in 9.3.3 is unresolved on silicon.
        _nextDmaChannel = 1;
        _watchdogCpuResetDue = watchdogExpired;
        if (watchdogExpired) _watchdogCpuResetType = type;
        _watchdogInternalResetUntil = watchdog && !watchdogExpired
            ? watchdogDeadline != 0 ? watchdogDeadline : Ticks + Sh7095Constants.WatchdogInternalResetCycles : 0;
        _watchdogResetGeneration = watchdog ? generation : 0;
        if (type == Sh7095ResetType.PowerOn)
        {
            Array.Clear(_sdramRows); Array.Clear(_sdramReady); Array.Clear(_sdramPrechargeAfter); _sdramOpen = 0;
            _dramRow = 0; _dramReady = 0; _dramOpen = false; _selfRefreshAreas = 0;
        }
        _resumePhysicalTransfer = _physicalReplyPending = false;
        _busTransaction = default; _previousBusArea = -1; _previousBusEnd = 0; _previousBusWrite = false;
        if (watchdog) Cpu.YieldExecution();
        else RequestCpuReset(type);
        SchedulePeripheralEvent(); if (!_executingCpu) Cpu.SynchronizeBusClock();
        if (oldA) TimerOutputAChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (oldB) TimerOutputBChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (oldWatchdog && !watchdog) WatchdogOverflowChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (!oldTx) _serialTransmitChanged?.Invoke(true);
        if (generation != _signalGeneration) return;
        if (!oldClockAcknowledge) ClockPauseAcknowledgeChanged?.Invoke(true);
    }
}
