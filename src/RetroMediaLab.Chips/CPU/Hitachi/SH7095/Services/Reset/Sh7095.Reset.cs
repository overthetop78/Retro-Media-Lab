using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;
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
        bool watchdog = origin == Sh7095ResetOrigin.Watchdog;
        byte resetControl = _io[0x83]; bool resetRead = _watchdogResetRead;
        if (type == Sh7095ResetType.Manual && !WatchdogInternalResetActive)
            AdvanceRefreshTimer(checked((int)(Ticks - _peripheralTicks)));
        bool oldA = _timerOutputA, oldB = _timerOutputB, oldWatchdog = _watchdogReleaseAt != 0, oldTx = _serialTxOutput;
        uint generation = ++_signalGeneration;
        ResetSerialState();
        _timerOutputA = _timerOutputB = false;
        if (!watchdog) _watchdogReleaseAt = 0;
        ResetCodeTracking();
        _fetchMapVersion++;
        ResetRegisters(type);
        _nmiPending = false; _dmaStatusRead = 0;
        if (watchdog) { _io[0x83] = resetControl; _watchdogResetRead = resetRead; }
        Array.Clear(_valid); Array.Clear(_cache); Array.Clear(_lru); Array.Clear(_tags);
        if (!watchdog) Array.Clear(_dreq);
        Array.Clear(_codeVersions);
        _ocra = _ocrb = 0xffff; _frtRemainder = _wdtRemainder = _dmaBudget = 0;
        if (!watchdog) _externalLevel = _externalVector = 0;
        if (type == Sh7095ResetType.PowerOn && !watchdog) Ticks = 0;
        _serialReady = 0; _peripheralTicks = Ticks; _nextPeripheralEvent = ulong.MaxValue;
        // DMAOR table and figure 9.5 select channel 1; the contrary sentence in 9.3.3 is unresolved on silicon.
        _nextDmaChannel = 1;
        _watchdogCpuResetDue = false;
        _watchdogInternalResetUntil = watchdog ? Ticks + C.WatchdogInternalResetCycles : 0;
        _watchdogResetGeneration = watchdog ? generation : 0;
        _inDma = false;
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
    }
}
