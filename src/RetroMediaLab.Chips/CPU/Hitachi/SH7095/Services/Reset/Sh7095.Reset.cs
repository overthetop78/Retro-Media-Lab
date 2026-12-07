namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void Reset(bool warm = false)
    {
        bool oldA = _timerOutputA, oldB = _timerOutputB, oldWatchdog = _watchdogReleaseAt != 0, oldTx = _serialTxOutput;
        uint generation = ++_signalGeneration;
        ResetSerialState();
        _timerOutputA = _timerOutputB = false; _watchdogReleaseAt = 0;
        ResetCodeTracking();
        _fetchMapVersion++;
        Array.Clear(_io); Array.Clear(_valid); Array.Clear(_cache); Array.Clear(_lru); Array.Clear(_tags); Array.Clear(_dreq); Array.Clear(_codeVersions);
        _io[0x80] = 0x18; _watchdogOverflowRead = false;
        _io[3] = 0xff; _io[4] = 0x84; _io[1] = 0xff; _io[0x10] = 1; _io[0x17] = 0xe0;
        SetIo32(0x1e0, 0x03f0); SetIo32(0x1e4, 0x00fc); SetIo32(0x1e8, 0xaaff);
        SetIo32(0x1ec, 0); SetIo32(0x1f0, 0); SetIo32(0x1f4, 0); SetIo32(0x1f8, 0);
        if (_busSlave == true) _io[0x1e2] |= 0x80;
        _ocra = _ocrb = 0xffff; _frtRemainder = _wdtRemainder = _dmaBudget = _externalLevel = _externalVector = 0;
        Ticks = _serialReady = _peripheralTicks = 0; _nextPeripheralEvent = ulong.MaxValue;
        // DMAOR table and figure 9.5 select channel 1; the contrary sentence in 9.3.3 is unresolved on silicon.
        _nextDmaChannel = 1;
        _refreshCompareRead = false;
        _inDma = false; Cpu.Reset(warm); SchedulePeripheralEvent(); Cpu.SynchronizeBusClock();
        if (oldA) TimerOutputAChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (oldB) TimerOutputBChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (oldWatchdog) WatchdogOverflowChanged?.Invoke(false);
        if (generation != _signalGeneration) return;
        if (!oldTx) _serialTransmitChanged?.Invoke(true);
    }
}
