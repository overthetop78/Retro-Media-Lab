namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadSubByte(uint address)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
            {
                if ((address & RegisterByteLaneMask) != 0)
                    return _bus.ReadPcm((address >> PcmByteAddressShift) & PcmAddressMask, (uint)SubCycles);
                return _bus.ReadSubOpenBusByte(address);
            }

            address &= SubRegisterAddressMask;
            if (address == MemoryControlLowAddress)
            {
                _bus.DetectSubPolling(1u << (int)MemoryControlLowAddress);
                return _registers[MemoryControlRegister].Low & SubMemoryByteReadMask;
            }
            if (address == CommunicationFlagsHighAddress)
            {
                _bus.DetectSubPolling(1u << (int)CommunicationFlagsHighAddress);
                return _registers[CommunicationFlagsRegister].High;
            }
            if (address == CdcControlHighAddress)
            {
                _bus.DetectSubPolling(1u << (int)CdcControlHighAddress);
                return _registers[CdcControlRegister].High;
            }
            if (address == GraphicsControlHighAddress)
            {
                _bus.DetectSubPolling(GraphicsPollingMask);
                return _registers[GraphicsControlRegister].High;
            }
            if (address == CdcRegisterDataLowAddress)
                return ReadCdcRegister();
            if (address == (ResetRegister << RegisterWordAddressShift))
                return _registers[SubResetStatusRegister].High;
            if (address == SubResetStatusLowAddress)
                return SubResetStatusValue;

            if (address >= FontOutputStartAddress && address <= FontOutputEndByteAddress)
            {
                int shift = (int)(((address & FontGroupAddressMask) ^ FontGroupAddressMask) << RegisterWordAddressShift);
                int bits = (_registers[FontPatternRegister].Word >> shift) << FontColorSelectorShift;
                if ((address & RegisterByteLaneMask) == 0)
                    bits >>= FontPixelsPerByte;
                int colors = _registers[FontColorRegister].Low;
                int first = (colors >> (bits & FontColorSelectorMask)) & PixelMask;
                bits >>= 1;
                int second = (colors >> (bits & FontColorSelectorMask)) & PixelMask;
                return (uint)(first | (second << PixelBits));
            }

            if ((address & SubCommunicationGroupMask) == SubCommunicationGroupValue)
                _bus.DetectSubPolling(1u << (int)(address & SubCommunicationPollingMask));
            else if ((address & SubcodeAreaBit) != 0)
                address &= SubcodeMirrorAddressMask;

            return (address & RegisterByteLaneMask) != 0
                ? _registers[(int)(address >> RegisterWordAddressShift)].Low
                : _registers[(int)(address >> RegisterWordAddressShift)].High;
        }
    }
}
