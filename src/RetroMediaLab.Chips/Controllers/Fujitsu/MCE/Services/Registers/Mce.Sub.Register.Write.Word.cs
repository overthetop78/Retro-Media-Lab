namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    public void WriteSubWord(uint address, uint data)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
            {
                _bus.WritePcm((address >> RegisterWordAddressShift) & PcmAddressMask, (byte)data, (uint)SubCycles);
                return;
            }

            switch (address & SubRegisterWordAddressMask)
            {
                case ResetRegister << RegisterWordAddressShift:
                    _registers[SubResetStatusRegister].High = (byte)(data >> RegisterByteBits);
                    if ((data & PeripheralResetReleasedBit) == 0)
                        _bus.ResetSystem();
                    return;
                case MemoryControlHighAddress:
                    WriteSubMemoryControl(data);
                    return;
                case CdcControlHighAddress:
                    _registers[CdcControlRegister].Word = (ushort)(data & (((uint)CdcDestinationMask << RegisterByteBits) | _bus.CdcAddressMask));
                    RestartSubCdcDma();
                    return;
                case CdcRegisterData << RegisterWordAddressShift:
                    WriteCdcRegister((byte)data);
                    return;
                case CdcHostDataRegister << RegisterWordAddressShift:
                    ReadCdcHost(CdcSubHostAccess);
                    return;
                case StopwatchRegister << RegisterWordAddressShift:
                    int ticks = (SubCycles - Stopwatch) / TimerCyclesPerTick;
                    Stopwatch += ticks * TimerCyclesPerTick;
                    _registers[StopwatchRegister].Word = 0;
                    return;
                case CommunicationFlagsHighAddress:
                    _bus.SynchronizeSubPolling(1u << (int)CommunicationFlagsLowAddress);
                    _registers[CommunicationFlagsRegister].Low = (byte)data;
                    return;
                case TimerHighAddress:
                    WriteSubTimer(data & RegisterByteDataMask);
                    return;
                case InterruptMaskRegister << RegisterWordAddressShift:
                    WriteSubInterruptMask(data & RegisterByteDataMask);
                    return;
                case DriveFaderAddress:
                    _bus.WriteDriveFader(data);
                    return;
                case CddControlRegister << RegisterWordAddressShift:
                    _registers[CddControlRegister].Low = (byte)(data & CddControlWriteMask);
                    return;
                case CddCommand4Register << RegisterWordAddressShift:
                    _registers[CddCommand4Register].Word = 0;
                    _bus.ProcessDriveCommand();
                    return;
                case GraphicsTraceBaseRegister << RegisterWordAddressShift:
                    _registers[GraphicsTraceBaseRegister].Word = (ushort)data;
                    Start(data, SubCycles);
                    return;
                default:
                    if ((address & SubCommunicationGroupMask) == SubWritableCommunicationStartAddress)
                        _bus.SynchronizeSubPolling(RegisterWordPollingMask << (int)((address - MainPollingAddressOffset) & SubCommunicationWordPollingMask));
                    else if ((address & SubCommunicationGroupMask) == SubCommunicationGroupValue)
                        return;
                    _registers[(int)((address >> RegisterWordAddressShift) & RegisterIndexMask)].Word = (ushort)data;
                    return;
            }
        }
    }
}
