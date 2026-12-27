namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadMainWord(uint address)
    {
        unchecked
        {
            uint index = address & MainRegisterAddressMask;
            if (index == (MemoryControlRegister << RegisterWordAddressShift))
            {
                _bus.DetectMainPolling(1u << (int)MemoryControlLowAddress);
                return _registers[MemoryControlRegister].Word & MainMemoryWordReadMask;
            }

            if (index == (CdcHostDataRegister << RegisterWordAddressShift))
            {
                if ((_registers[CdcControlRegister].High & CdcDataReadyBit) == 0)
                    _bus.SynchronizeSubCpu();
                return ReadCdcHost(CdcMainHostAccess);
            }

            if (index == MainBootLatchAddress)
                return _bus.BootLatch;

            if (index == (StopwatchRegister << RegisterWordAddressShift))
            {
                uint cycles = _bus.MainCycleInSubClock;
                return ((uint)_registers[StopwatchRegister].Word +
                    ((cycles - (uint)Stopwatch) / (uint)TimerCyclesPerTick)) & (uint)StopwatchCounterMask;
            }

            if (index == CdcControlHighAddress)
                return (uint)_registers[CdcControlRegister].High << RegisterByteBits;

            if (index < MainReadableRegisterLimit)
            {
                if (index >= MainCommunicationStart)
                {
                    _bus.SynchronizeSubCpu();
                    _bus.DetectMainPolling(RegisterWordPollingMask << (int)(index - MainPollingAddressOffset));
                }
                return _registers[(int)(index >> RegisterWordAddressShift)].Word;
            }

            return _bus.ReadMainBusWord(address);
        }
    }
}
