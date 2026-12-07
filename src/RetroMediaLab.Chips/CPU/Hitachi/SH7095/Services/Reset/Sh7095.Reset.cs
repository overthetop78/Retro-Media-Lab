namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void Reset(bool warm = false)
    {
        ResetCodeTracking();
        _fetchMapVersion++;
        Array.Clear(_io); Array.Clear(_valid); Array.Clear(_cache); Array.Clear(_lru); Array.Clear(_tags); Array.Clear(_dreq); Array.Clear(_codeVersions);
        _io[4] = 0x84; _io[1] = 0xff; _io[0x10] = 1; _io[0x17] = 0xe0;
        _io[0x1e2] = _busSlave == true ? (byte)0x80 : (byte)0;
        _ocra = _ocrb = 0xffff; _frtRemainder = _wdtRemainder = _dmaBudget = _externalLevel = _externalVector = 0;
        Ticks = _serialReady = _peripheralTicks = 0; _nextPeripheralEvent = ulong.MaxValue;
        _inDma = false; Cpu.Reset(warm); SchedulePeripheralEvent(); Cpu.SynchronizeBusClock();
    }
}
