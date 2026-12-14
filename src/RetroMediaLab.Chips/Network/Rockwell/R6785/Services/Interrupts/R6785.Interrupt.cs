namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private byte GetMaskedStatus(int register) => (byte)(DspRam[R6785Registers.InterruptMaskAddress[register]] & Registers.Data[register]);
    private void UpdateInterrupt()
    {
        Registers.RDBIA = (byte)(Registers.RDBIE & Registers.RDBF);
        Registers.TDBIA = (byte)(Registers.TDBIE & Registers.TDBE);
        _bus.SetInterrupt((Registers.NCIA | Registers.NSIA | Registers.RDBIA | Registers.TDBIA) != 0);
    }

    private void SetStatusBit(int register, int bit, bool value)
    {
        int mask = 1 << bit;
        if (((Registers.Data[register] & mask) != 0) != value)
        {
            if (Registers.NSIE == 0)
            {
                Registers.Data[register] = (byte)((Registers.Data[register] & ~mask) | (value ? mask : 0));
            }
            else
            {
                byte before = GetMaskedStatus(register);
                Registers.Data[register] = (byte)((Registers.Data[register] & ~mask) | (value ? mask : 0));
                if (before != GetMaskedStatus(register))
                    Registers.NSIA = 1;
            }
        }
    }
}
