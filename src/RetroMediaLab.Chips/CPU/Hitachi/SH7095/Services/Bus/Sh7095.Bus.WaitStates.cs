using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public int WaitStates(uint address, bool write)
    {
        if (address >= 0xfffffe00 || (DecodeCompatibleRegion(address)) >= 2) return 0;
        if (_physicalBus is not null && IsPhysicalAddress(address)) return 0;
        uint physical = address & C.PhysicalAddressMask;
        if (_memoryMode == Sh7095MemoryMode.DirectMapped)
            return !write && address < 0x20000000 && (_io[0x92] & 5) == 1 ? 0 : _external.WaitStates(physical, write);
        if (!write && address < 0x20000000 && (_io[0x92] & 1) != 0 && ((_io[0x92] & 4) == 0 || FindLine(physical) >= 0)) return 0;
        return _external.WaitStates(physical, write);
    }
    public readonly partial struct CpuBus
    {
        public int WaitStates(uint address, bool write)
        {
            int value = owner.WaitStates(address, write);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return value;
        }
        public int MaximumWaitStates => owner._physicalBus is null ? owner._external.MaximumWaitStates : -1;
    }
}
