namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private byte ReadCdcRegister()
    {
        byte data = _bus.ReadCdcRegister(_registers[CdcControlRegister].Low);
        AdvanceCdcRegisterAddress();
        return data;
    }

    private void WriteCdcRegister(byte data)
    {
        _bus.WriteCdcRegister(_registers[CdcControlRegister].Low, data);
        AdvanceCdcRegisterAddress();
    }

    private void AdvanceCdcRegisterAddress()
    {
        ref var address = ref _registers[CdcControlRegister];
        if (address.Low != 0)
            address.Low = (byte)((address.Low + 1) & _bus.CdcAddressMask);
    }
}
