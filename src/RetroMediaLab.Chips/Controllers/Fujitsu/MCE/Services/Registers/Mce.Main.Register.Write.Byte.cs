namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteMainByte(uint address, uint data)
    {
        unchecked
        {
            switch (address & MainRegisterAddressMask)
            {
                case ResetRegister << RegisterWordAddressShift:
                    if ((data & MainCpuInterruptRequestMask) != 0 &&
                        (_registers[InterruptMaskRegister].Low & MainCpuInterruptPendingMask) != 0)
                    {
                        _bus.SynchronizeMainPolling(MainInterruptPollingSyncMask);
                        _registers[ResetRegister].High |= MainCpuInterruptRequestMask;
                        PendingInterrupts |= MainCpuInterruptPendingMask;
                        _bus.UpdateSubIrq((uint)((PendingInterrupts & _registers[InterruptMaskRegister].Low) >> InterruptPriorityShift));
                    }
                    return;

                case MainResetLowAddress:
                    WriteMainCpuControl(data);
                    return;

                case MemoryControlHighAddress:
                    _registers[MemoryControlRegister].High = (byte)data;
                    return;

                case MemoryControlLowAddress:
                    WriteMainMemoryControl(data, MainProgramBankWriteMask);
                    return;

                case CommunicationFlagsHighAddress:
                case CommunicationFlagsLowAddress:
                    _bus.SynchronizeMainPolling(1u << (int)CommunicationFlagsHighAddress);
                    _registers[CommunicationFlagsRegister].High = (byte)data;
                    return;

                default:
                    if ((address & MainWritableCommunicationMask) == MainWritableCommunicationValue)
                    {
                        _bus.SynchronizeMainPolling(1u << (int)(address & MainCommunicationPollingMask));
                        int index = (int)((address >> RegisterWordAddressShift) & RegisterIndexMask);
                        if ((address & RegisterByteLaneMask) != 0)
                            _registers[index].Low = (byte)data;
                        else
                            _registers[index].High = (byte)data;
                        return;
                    }
                    _bus.WriteMainUnusedByte(address, data);
                    return;
            }
        }
    }
}
