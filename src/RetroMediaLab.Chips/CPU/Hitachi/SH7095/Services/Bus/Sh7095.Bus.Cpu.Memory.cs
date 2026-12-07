using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public readonly partial struct CpuBus
    {
        public Sh2NativeReadMap GetNativeReadMap() => owner.GetNativeReadMap();

        public Sh2NativeReadCache GetNativeReadCache() => new(owner._cache, owner._tags, owner._valid, owner._io, owner._nativeReadPolicy, owner._lru);

        public byte Read8(uint address) => owner.Read8(address);

        public ushort Read16(uint address) => owner.Read16(address);

        public uint Read32(uint address) => owner.Read32(address);

        public ushort Fetch16(uint address) => owner.Fetch16(address);

        public ushort Fetch16(uint address, out int waitStates) => owner.Fetch16(address, out waitStates);

        public void Write8(uint address, byte value) => owner.Write8(address, value);

        public void Write16(uint address, ushort value) => owner.Write16(address, value);

        public void Write32(uint address, uint value) => owner.Write32(address, value);
    }
}
