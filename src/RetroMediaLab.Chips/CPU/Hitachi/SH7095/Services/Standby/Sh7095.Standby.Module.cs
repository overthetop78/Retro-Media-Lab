namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool TimerModuleStopped => (_io[0x91] & 2) != 0 || InStandby;
    private bool SerialModuleStopped => (_io[0x91] & 1) != 0 || InStandby;

    private void ResetStoppedTimer()
    {
        Array.Clear(_io, 0x10, 10); _io[0x10] = 1; _io[0x17] = 0xe0;
        _ocra = _ocrb = 0xffff; _frtRemainder = 0;
        bool a = _timerOutputA, b = _timerOutputB; _timerOutputA = _timerOutputB = false;
        uint generation = _signalGeneration;
        if (a) TimerOutputAChanged?.Invoke(false);
        if (generation == _signalGeneration && b) TimerOutputBChanged?.Invoke(false);
    }

    private void ResetStoppedSerial()
    {
        bool low = !_serialTxOutput, lowClock = !_serialClockOutput;
        uint generation = _signalGeneration;
        ResetSerialState(); Array.Clear(_io, 0, 6);
        _io[1] = _io[3] = 0xff; _io[4] = 0x84;
        if (low) _serialTransmitChanged?.Invoke(true);
        if (generation == _signalGeneration && lowClock) _serialClockChanged?.Invoke(true);
    }
}
