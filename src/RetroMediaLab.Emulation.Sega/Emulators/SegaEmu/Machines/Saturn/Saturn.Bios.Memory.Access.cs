using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal readonly struct SaturnChipBiosMemory(Sh7095 chip) : ISh2Bus
{
    public byte Read8(uint address) => chip.Read8(address);
    public ushort Read16(uint address) => chip.Read16(address);
    public uint Read32(uint address) => chip.Read32(address);
    public void Write8(uint address, byte value) => chip.Write8(address, value);
    public void Write16(uint address, ushort value) => chip.Write16(address, value);
    public void Write32(uint address, uint value) => chip.Write32(address, value);
}
