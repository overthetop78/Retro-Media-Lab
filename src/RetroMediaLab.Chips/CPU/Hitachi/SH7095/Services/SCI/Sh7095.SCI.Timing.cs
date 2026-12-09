namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    // SH7095 manual 13.2.8, tables 13.3-13.6:
    // BRR=0, CKS=0 gives phi/128 or phi/16.
    private static ulong SerialBitClocks(byte mode, byte brr) =>
        (ulong)(((mode & 0x80) == 0 ? 128u : 16u) * (brr + 1u) * (1u << ((mode & 3) * 2)));

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void CompleteSerialTransmission()
    {
        if ((_serialReady | _serialRxSample | _serialNextClock) == 0) return;
        ProcessSerialEvents();
    }

    private void ProcessSerialEvents()
    {
        if (_serialProcessing) return;
        _serialProcessing = true;
        try
        {
            uint generation = _signalGeneration;
            MaterializeAsyncTransmit();
            if (generation != _signalGeneration) return;
            while (_serialRxSample != 0 && _serialRxSample <= Ticks)
            {
                SampleSerialReceive();
                if (generation != _signalGeneration) return;
            }
            if (_serialNextClock != 0 && _serialNextClock <= Ticks) ClockSerialInternal();
            if (generation != _signalGeneration) return;
            UpdateSerialTransmitDeadline(); UpdateSerialClockSchedule();
        }
        finally { _serialProcessing = false; }
    }

    private ulong NextSerialEvent(ulong next)
    {
        if (_serialReady != 0) next = Math.Min(next, _serialReady);
        if (_serialRxSample != 0) next = Math.Min(next, _serialRxSample);
        if (_serialNextClock != 0) next = Math.Min(next, _serialNextClock);
        return next;
    }
}
