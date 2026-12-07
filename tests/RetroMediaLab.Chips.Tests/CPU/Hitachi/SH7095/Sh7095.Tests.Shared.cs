using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
    private sealed class DmaBus : ISh2Bus
    {
        public int CpuReads, DmaReads, Writes, Width;
        public Action? AfterDmaRead;
        public List<uint> ReadAddresses = [], WriteAddresses = [];
        public byte Read8(uint address) { CpuReads++; return 0; }
        public ushort Read16(uint address) { CpuReads++; return 0; }
        public uint Read32(uint address) { CpuReads++; return 0; }
        public byte ReadDma8(uint address) { DmaReads++; Width = 1; AfterDmaRead?.Invoke(); return 0x12; }
        public ushort ReadDma16(uint address) { DmaReads++; Width = 2; return 0x1234; }
        public uint ReadDma32(uint address) { DmaReads++; Width = 4; ReadAddresses.Add(address); return 0x12345678; }
        public void Write8(uint address, byte value) { Assert.Equal((byte)0x12, value); Writes++; }
        public void Write16(uint address, ushort value) { Assert.Equal((ushort)0x1234, value); Writes++; }
        public void Write32(uint address, uint value) { Assert.Equal(0x12345678u, value); WriteAddresses.Add(address); Writes++; }
    }

    private sealed class Bus : ISh2Bus
    {
        public byte Read8(uint address) => 0; public ushort Read16(uint address) => 0; public uint Read32(uint address) => 0;
        public void Write8(uint address, byte value) { } public void Write16(uint address, ushort value) { } public void Write32(uint address, uint value) { }
    }
}
