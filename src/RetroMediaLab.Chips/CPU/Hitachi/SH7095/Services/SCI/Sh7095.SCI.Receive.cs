using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void ReceiveSerial(byte data)
    {
        if ((_io[C.SerialControlRegister] & C.SerialReceiveEnable) == 0) return;
        if ((_io[C.SerialStatusRegister] & C.SerialErrors) != 0) return;
        if ((_io[C.SerialStatusRegister] & C.SerialReceiveFull) != 0)
        {
            _io[C.SerialStatusRegister] |= C.SerialOverrun;
            UpdateInterrupt();
            return;
        }
        _io[C.SerialReceiveRegister] = data;
        _io[C.SerialStatusRegister] |= C.SerialReceiveFull;
        UpdateInterrupt();
    }
}
