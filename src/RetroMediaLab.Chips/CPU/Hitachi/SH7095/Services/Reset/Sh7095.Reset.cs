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

    private void ResetCore(Sh7095ResetType type)
    {
        if (type == Sh7095ResetType.Manual)
            AdvanceRefreshTimer(checked((int)(Ticks - _peripheralTicks)));
        bool oldA = _timerOutputA, oldB = _timerOutputB, oldWatchdog = _watchdogReleaseAt != 0, oldTx = _serialTxOutput;
        uint generation = ++_signalGeneration;
        ResetSerialState();
        _timerOutputA = _timerOutputB = false; _watchdogReleaseAt = 0;
        ResetCodeTracking();
        _fetchMapVersion++;
        ResetRegisters(type);
        Array.Clear(_valid); Array.Clear(_cache); Array.Clear(_lru); Array.Clear(_tags); Array.Clear(_dreq); Array.Clear(_codeVersions);
        _ocra = _ocrb = 0xffff; _frtRemainder = _wdtRemainder = _dmaBudget = _externalLevel = _externalVector = 0;
        if (type == Sh7095ResetType.PowerOn) Ticks = 0;
        _serialReady = 0; _peripheralTicks = Ticks; _nextPeripheralEvent = ulong.MaxValue;
        // DMAOR table and figure 9.5 select channel 1; the contrary sentence in 9.3.3 is unresolved on silicon.
        _nextDmaChannel = 1;
        _inDma = false; Cpu.Reset(type == Sh7095ResetType.Manual); SchedulePeripheralEvent(); Cpu.SynchronizeBusClock();
        if (oldA) TimerOutputAChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (oldB) TimerOutputBChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (oldWatchdog) WatchdogOverflowChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (!oldTx) _serialTransmitChanged?.Invoke(true);
    }
}
