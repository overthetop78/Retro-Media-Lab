namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void WriteMainWord(uint address, uint data)
    {
        unchecked
        {
            switch (address & MainRegisterWordAddressMask)
            {
                case ResetRegister << RegisterWordAddressShift:
                    WriteMainCpuControl(data);
                    if ((data & MainCpuInterruptWordRequestMask) != 0 &&
                        (_registers[InterruptMaskRegister].Low & MainCpuInterruptPendingMask) != 0)
                    {
                        _registers[ResetRegister].High |= MainCpuInterruptRequestMask;
                        PendingInterrupts |= MainCpuInterruptPendingMask;
                        _bus.UpdateSubIrq((uint)((PendingInterrupts & _registers[InterruptMaskRegister].Low) >> InterruptPriorityShift));
                    }
                    return;

                case MemoryControlHighAddress:
                    WriteMainMemoryControl(data, MainMemoryWordWriteMask);
                    return;

                case MainBootLatchAddress:
                    _bus.BootLatch = (ushort)data;
                    return;

                case CdcHostDataRegister << RegisterWordAddressShift:
                    ReadCdcHost(CdcMainHostAccess);
                    return;

                case CommunicationFlagsHighAddress:
                    _bus.SynchronizeMainPolling(1u << (int)CommunicationFlagsHighAddress);
                    _registers[CommunicationFlagsRegister].High = (byte)data;
                    return;

                default:
                    if ((address & MainWritableCommunicationMask) == MainWritableCommunicationValue)
                    {
                        _bus.SynchronizeMainPolling(RegisterWordPollingMask << (int)(address & (MainCommunicationPollingMask & ~RegisterByteLaneMask)));
                        _registers[(int)((address >> RegisterWordAddressShift) & RegisterIndexMask)].Word = (ushort)data;
                        return;
                    }
                    _bus.WriteMainUnusedWord(address, data);
                    return;
            }
        }
    }
}
