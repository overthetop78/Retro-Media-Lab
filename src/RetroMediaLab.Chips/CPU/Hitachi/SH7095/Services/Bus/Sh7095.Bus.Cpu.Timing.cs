using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    internal readonly partial struct CpuBus
    {
        public bool TryGetNativeIdleClocks(uint firstAddress, int words, out int clocks)
        {
            clocks = 0;
            if (owner._ubcEnabled) return false;
            if (words is < 2 or > 3 || owner._memoryMode != Sh7095MemoryMode.Cached
                // Instruction-inhibited cached aliases may still get zero
                // data waits from an existing line. Keep that case in the helper.
                || firstAddress < 0x20000000 && (owner._io[0x92] & 3) == 3
                || !owner.TryMapFetch(firstAddress, out var memory, out uint start, out _)
                || firstAddress < start || (ulong)(firstAddress - start) + (uint)(words * 2) > (ulong)memory.Length) return false;
            if ((firstAddress >> 29) == 6
                || firstAddress < 0x20000000 && (owner._io[0x92] & 3) == 1)
            { clocks = words + 1; return true; }
            return owner._external is ISh2NativeIdleBus provider
                && provider.TryGetNativeIdleClocks(firstAddress & 0x1fffffff, words, out clocks);
        }



        public int CyclesUntilEvent
        {
            get
            {
                ulong remaining = owner._nextPeripheralEvent > owner.Ticks ? owner._nextPeripheralEvent - owner.Ticks : 0;
                return Math.Min((int)Math.Min(int.MaxValue, remaining), owner._external.CyclesUntilEvent);
            }
        }

        public bool DeferClockUpdates => true;

        public ulong NextEventCycle => Math.Min(owner._nextPeripheralEvent, owner._external.NextEventCycle);

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool IsTimedAccess(uint address)
        {
            if (address >= 0x40000000u) return (address >> 29) != 6;
            if (owner._physicalBus is not null && (address & 0x1fffffffu) < 0x08000000u) return true;
            bool timed = owner._external.IsTimedAccess(address & Sh7095Constants.PhysicalAddressMask);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return timed;
        }

        public void AdvanceCycles(int clocks)
        {
            owner.AdvanceCycles(clocks);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
        }
    }
}
