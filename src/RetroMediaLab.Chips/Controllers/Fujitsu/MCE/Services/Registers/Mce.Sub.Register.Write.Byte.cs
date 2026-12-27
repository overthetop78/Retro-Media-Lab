namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteSubByte(uint address, uint data)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
            {
                if ((address & RegisterByteLaneMask) != 0)
                    _bus.WritePcm((address >> PcmByteAddressShift) & PcmAddressMask, (byte)data, (uint)SubCycles);
                else
                    _bus.WriteSubUnusedByte(address, data);
                return;
            }

            switch (address & SubRegisterAddressMask)
            {
                case ResetRegister << RegisterWordAddressShift:
                    _registers[SubResetStatusRegister].High = (byte)data;
                    return;
                case SubResetStatusLowAddress:
                    if ((data & PeripheralResetReleasedBit) == 0)
                        _bus.ResetSystem();
                    return;
                case MemoryControlLowAddress:
                case MemoryControlHighAddress:
                    WriteSubMemoryControl(data);
                    return;
                case CdcControlHighAddress:
                    _registers[CdcControlRegister].High = (byte)(data & CdcDestinationMask);
                    RestartSubCdcDma();
                    return;
                case CdcControlLowAddress:
                    _registers[CdcControlRegister].Low = (byte)(data & _bus.CdcAddressMask);
                    return;
                case CdcRegisterDataLowAddress:
                    WriteCdcRegister((byte)data);
                    return;
                case CommunicationFlagsLowAddress:
                case CommunicationFlagsHighAddress:
                    _bus.SynchronizeSubPolling(1u << (int)CommunicationFlagsLowAddress);
                    _registers[CommunicationFlagsRegister].Low = (byte)data;
                    return;
                case TimerLowAddress:
                case TimerHighAddress:
                    WriteSubTimer(data);
                    return;
                case InterruptMaskLowAddress:
                    WriteSubInterruptMask(data);
                    return;
                case FontColorLowAddress:
                case FontColorHighAddress:
                    _registers[FontColorRegister].Low = (byte)data;
                    return;
                default:
                    uint registerAddress = address & SubRegisterWordAddressMask;
                    if (registerAddress >= SubWritableCommunicationStartAddress && registerAddress <= SubWritableCommunicationEndAddress)
                        _bus.SynchronizeSubPolling(1u << (int)((address - MainPollingAddressOffset) & SubCommunicationPollingMask));
                    else if (registerAddress >= SubCommunicationGroupValue && registerAddress <= SubReadOnlyCommunicationEndAddress)
                        return;
                    else if ((registerAddress >= (CdcHostDataRegister << RegisterWordAddressShift) && registerAddress <= StopwatchLowAddress) ||
                        registerAddress == DriveFaderAddress ||
                        (registerAddress >= GraphicsMapBaseAddress && registerAddress <= GraphicsTraceEndAddress))
                    {
                        WriteSubWord(address, (data << RegisterByteBits) | (data & RegisterByteDataMask));
                        return;
                    }
                    if ((address & RegisterByteLaneMask) != 0)
                        _registers[(int)(registerAddress >> RegisterWordAddressShift)].Low = (byte)data;
                    else
                        _registers[(int)(registerAddress >> RegisterWordAddressShift)].High = (byte)data;
                    return;
            }
        }
    }
}
