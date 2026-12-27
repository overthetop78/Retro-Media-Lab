namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadMainByte(uint address)
    {
        uint index = address & MainRegisterAddressMask;
        if (index == MemoryControlLowAddress)
        {
            _bus.DetectMainPolling(1u << (int)MemoryControlLowAddress);
            return _registers[MemoryControlRegister].Low & MainMemoryByteReadMask;
        }

        if (index == CdcControlHighAddress)
        {
            _bus.SynchronizeSubCpu();
            return _registers[CdcControlRegister].High & MainCdcStatusReadMask;
        }

        if (index == CdcControlLowAddress)
            return 0;

        if (index == CommunicationFlagsLowAddress)
        {
            _bus.SynchronizeSubCpu();
            _bus.DetectMainPolling(1u << (int)CommunicationFlagsLowAddress);
            return _registers[CommunicationFlagsRegister].Low;
        }

        if (index == (ResetRegister << RegisterWordAddressShift))
        {
            _bus.SynchronizeSubCpu();
            return _registers[ResetRegister].High;
        }

        if (index < MainReadableRegisterLimit)
        {
            if (index >= MainCommunicationStart)
                _bus.DetectMainPolling(1u << (int)(index - MainPollingAddressOffset));

            return (address & RegisterByteLaneMask) != 0
                ? _registers[(int)(index >> RegisterWordAddressShift)].Low
                : _registers[(int)(index >> RegisterWordAddressShift)].High;
        }

        return _bus.ReadMainBusByte(address);
    }
}
