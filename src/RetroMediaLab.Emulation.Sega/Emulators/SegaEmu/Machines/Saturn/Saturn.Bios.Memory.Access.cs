using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

// Transitional view of the existing bus; no memory or chip instance is copied.
internal readonly struct SaturnLegacyBiosMemory(Sh2Bus bus) : ISh2Bus
{
    public byte Read8(uint address) => bus.Read8(address);
    public ushort Read16(uint address) => bus.Read16(address);
    public uint Read32(uint address) => bus.Read32(address);
    public void Write8(uint address, byte value) => bus.Write8(address, value);
    public void Write16(uint address, ushort value) => bus.Write16(address, value);
    public void Write32(uint address, uint value) => bus.Write32(address, value);
}

internal readonly struct SaturnChipBiosMemory(Sh7095 chip) : ISh2Bus
{
    public byte Read8(uint address) => chip.Read8(address);
    public ushort Read16(uint address) => chip.Read16(address);
    public uint Read32(uint address) => chip.Read32(address);
    public void Write8(uint address, byte value) => chip.Write8(address, value);
    public void Write16(uint address, ushort value) => chip.Write16(address, value);
    public void Write32(uint address, uint value) => chip.Write32(address, value);
}
