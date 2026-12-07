using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void CompleteSerialTransmission()
    {
        if (_serialReady != 0 && Ticks >= _serialReady) { _serialReady = 0; _io[C.SerialStatusRegister] |= 0x84; SerialTransmitted?.Invoke(_io[3]); }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void StartSerialTransmission()
    {
        _io[C.SerialStatusRegister] &= 0x7b; _serialReady = Ticks + SerialTransmissionClocks;
    }
}
