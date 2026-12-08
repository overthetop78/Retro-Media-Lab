namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool TryWriteInterruptRegister(int offset, byte value)
    {
        switch (offset)
        {
            case 0xe0:
            case 0xe1: value &= 1; break;
            case 0xe2:
            case 0x60: break;
            case 0xe3: value &= 0xf0; break;
            case 0x61:
            case 0x69: value = 0; break;
            case >= 0x62 and <= 0x68:
            case 0xe4:
            case 0xe5: value &= 0x7f; break;
            default: return false;
        }
        if (_io[offset] == value) return true;
        _io[offset] = value;
        UpdateInterrupt();
        return true;
    }
}
