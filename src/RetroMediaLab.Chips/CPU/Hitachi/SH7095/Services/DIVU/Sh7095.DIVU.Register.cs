namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool IsDivisionRegister(uint address) => address is >= 0xffffff00 and <= 0xffffff1c && (address & 3) == 0;

    private uint ReadDivisionRegister(uint address)
    {
        if (!WaitForDivision())
        {
            if (_executingCpu) AbortCpuTransition();
            return 0;
        }
        return Io32((int)(address & 511));
    }

    private void WriteDivisionRegister(uint address, uint value)
    {
        if (!WaitForDivision()) return;
        ApplyDivisionRegister(address, value);
    }

    private void ApplyDivisionRegister(uint address, uint value)
    {
        int offset = (int)(address & 511);
        if (offset == 0x108) value &= 3;
        if (offset == 0x10c) value &= 0x7f;
        SetIo32(offset, value);
        if (offset == 0x104) Divide(false);
        else if (offset == 0x114) Divide(true);
        else UpdateInterrupt();
    }
}
