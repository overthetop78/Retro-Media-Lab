using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    internal readonly partial struct CpuBus
    {
        public Sh2NativeReadMap GetNativeReadMap()
        {
            var value = owner.GetNativeReadMap();
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return value;
        }

        public Sh2NativeReadCache GetNativeReadCache() => owner._ubcEnabled ? default : owner._physicalBus is not null && (owner.Io32(0x1e0) & 0x1000) != 0
            ? default : new(owner._cache, owner._tags, owner._valid, owner._io, owner._nativeReadPolicy, owner._lru);

        public byte Read8(uint address)
        {
            byte value = owner.Read8(address);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._ubcEnabled) owner.ObserveUbcCycle(address, value, 1, false);
            return value;
        }

        public ushort Read16(uint address)
        {
            ushort value = owner.Read16(address);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._ubcEnabled) owner.ObserveUbcCycle(address, value, 2, false);
            return value;
        }

        public uint Read32(uint address)
        {
            uint value = owner.Read32(address);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._ubcEnabled) owner.ObserveUbcCycle(address, value, 4, false);
            return value;
        }

        public ushort Fetch16(uint address)
        {
            ushort value = owner.Fetch16(address);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return value;
        }

        public ushort Fetch16(uint address, out int waitStates)
        {
            ushort value = owner.Fetch16(address, out waitStates);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return value;
        }

        public void Write8(uint address, byte value)
        {
            owner.Write8(address, value);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._ubcEnabled) owner.ObserveUbcCycle(address, value, 1, true);
        }

        public void Write16(uint address, ushort value)
        {
            owner.Write16(address, value);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._ubcEnabled) owner.ObserveUbcCycle(address, value, 2, true);
        }

        public void Write32(uint address, uint value)
        {
            owner.Write32(address, value);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._ubcEnabled) owner.ObserveUbcCycle(address, value, 4, true);
        }

    }
}
