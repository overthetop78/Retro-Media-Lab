namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadSubWord(uint address)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
                return _bus.ReadPcm((address >> PcmByteAddressShift) & PcmAddressMask, (uint)SubCycles);
            address &= SubRegisterAddressMask;
            if (address == MemoryControlHighAddress)
            {
                _bus.DetectSubPolling(1u << (int)MemoryControlLowAddress);
                return _registers[MemoryControlRegister].Word & SubMemoryWordReadMask;
            }
            if (address == (CdcHostDataRegister << RegisterWordAddressShift))
                return ReadCdcHost(CdcSubHostAccess);
            if (address == (ResetRegister << RegisterWordAddressShift))
                return _registers[SubResetStatusRegister].Word;
            if (address == (StopwatchRegister << RegisterWordAddressShift))
                return (uint)((_registers[StopwatchRegister].Word + ((SubCycles - Stopwatch) / TimerCyclesPerTick)) & StopwatchCounterMask);

            if (address >= FontOutputStartAddress && address <= FontOutputEndWordAddress)
            {
                int shift = (int)(((address & FontGroupAddressMask) ^ FontGroupAddressMask) << RegisterWordAddressShift);
                int bits = (_registers[FontPatternRegister].Word >> shift) << FontColorSelectorShift;
                int colors = _registers[FontColorRegister].Low;
                int data = (colors >> (bits & FontColorSelectorMask)) & PixelMask;
                bits >>= 1;
                data |= ((colors >> (bits & FontColorSelectorMask)) & PixelMask) << PixelBits;
                bits >>= 1;
                data |= ((colors >> (bits & FontColorSelectorMask)) & PixelMask) << RegisterByteBits;
                bits >>= 1;
                data |= ((colors >> (bits & FontColorSelectorMask)) & PixelMask) << (RegisterByteBits + PixelBits);
                return (uint)data;
            }

            if (address == (CdcRegisterData << RegisterWordAddressShift))
                return ReadCdcRegister();
            if ((address & SubCommunicationGroupMask) == SubCommunicationGroupValue)
            {
                _bus.SynchronizeMainCpu();
                _bus.DetectSubPolling(RegisterWordPollingMask << (int)(address & (SubCommunicationPollingMask & ~RegisterByteLaneMask)));
            }
            else if ((address & SubcodeAreaBit) != 0)
                address &= SubcodeMirrorAddressMask;

            return _registers[(int)(address >> RegisterWordAddressShift)].Word;
        }
    }
}
