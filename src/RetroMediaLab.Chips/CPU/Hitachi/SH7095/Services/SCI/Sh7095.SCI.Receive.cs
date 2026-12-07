using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void ReceiveSerial(byte data)
    {
        if ((_io[2] & 0x10) == 0) return;
        if ((_io[C.SerialStatusRegister] & 0x40) != 0) _io[C.SerialStatusRegister] |= 0x20;
        _io[5] = data; _io[C.SerialStatusRegister] |= 0x40; UpdateInterrupt();
    }
}
