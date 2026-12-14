namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void WriteDspMemory()
    {
        if (Registers.MEACC == 0)
            return;
        Registers.MEACC = 0;
        Registers.NEWS = 1;
        int address = Registers.MemoryAddress;
        byte method = DspAccessMethods[address];
        if (method == 0)
        {
            _bus.ReportUnsupportedDspAccess(address, Registers.MEMW != 0 ? 1 : 2);
        }
        else if (Registers.MEMW != 0)
        {
            switch (method)
            {
                case DspByteAccess:
                case DspSplitWordAccess:
                    DspRam[address] = (byte)Registers.MEDA;
                    break;
                case DspWordAccess:
                    DspRam[address] = (byte)Registers.MEDA;
                    _dspHighBytes[address] = (byte)(Registers.MEDA >> DspByteShift);
                    break;
            }
        }
        else
        {
            switch (method)
            {
                case DspByteAccess:
                case DspReadOnlyByteAccess:
                    Registers.MEDA = (ushort)((Registers.MEDA & DspPreservedHighByteMask) | DspRam[address]);
                    break;
                case DspSplitWordAccess:
                case DspReadOnlySplitWordAccess:
                    Registers.MEDA = (ushort)(DspRam[address] | (DspRam[address + 1] << DspByteShift));
                    break;
                default:
                    byte high = address == DspV34RemoteModeDataRateCapabilityAddress ? DspRam[DspRateSequenceHighAddress] : _dspHighBytes[address];
                    Registers.MEDA = (ushort)(DspRam[address] | (high << DspByteShift));
                    break;
            }
        }

        if (Registers.NSIE != 0 && (DspRam[DspNEWSMaskingRegisterForCONFAddress] & DspMemoryInterruptDisabledMask) == 0)
        {
            Registers.NSIA = 1;
        }
    }
}
