using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int WaitStates(uint address, bool write)
    {
        if (address >= 0x40000000u) return 0;
        uint physical = address & Sh7095Constants.PhysicalAddressMask;
        if (_physicalBus is not null && physical < 0x08000000u) return 0;
        if (!write && address < 0x20000000u)
        {
            byte ccr = _io[0x92];
            if ((ccr & 1) != 0)
            {
                if ((ccr & 4) == 0) return 0;
                if (_memoryMode != Sh7095MemoryMode.DirectMapped && FindLine(physical) >= 0) return 0;
            }
        }
        return _external.WaitStates(physical, write);
    }
    internal readonly partial struct CpuBus
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public int WaitStates(uint address, bool write)
        {
            int value = owner.WaitStates(address, write);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return value;
        }
        public int MaximumWaitStates => owner._physicalBus is null ? owner._external.MaximumWaitStates : -1;
    }
}
