namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private ushort ReadCdcHost(byte access)
    {
        ushort data = _registers[CdcHostDataRegister].Word;
        ref var control = ref _registers[CdcControlRegister];
        if ((control.High & CdcHostAccessMask) != access)
            return data;
        if ((control.High & CdcTransferCompleteBit) != 0)
            control.High &= CdcDataReadyClear;
        else
        {
            _registers[CdcHostDataRegister].Word = _bus.PeekCdcTransferWord();
            _bus.AdvanceCdcTransferWord();
        }
        return data;
    }
}
