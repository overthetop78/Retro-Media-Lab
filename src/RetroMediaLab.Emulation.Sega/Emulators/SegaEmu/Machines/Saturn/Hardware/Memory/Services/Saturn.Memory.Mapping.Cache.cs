using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.YGR;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
public sealed partial class SaturnMemory
{
    private uint ReadCacheRefill(Peripherals peripherals, (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) cartridge, uint address)
    {
        address &= 0x0FFFFFFF;

        if (address <= 0x00FFFFF)
            return BiosRomMemoryReadLong(address);
        if (address >= 0x0100000 && address <= 0x017FFFF)
            return peripherals.Smpc.ReadLong(address);
        if (address >= 0x0180000 && address <= 0x01FFFFF)
            return BupRamMemoryReadLong(address);
        if (address >= 0x0200000 && address <= 0x02FFFFF)
            return LowWramMemoryReadLong(address);
        if (address >= 0x1000000 && address <= 0x17FFFFF)
            return 0;
        if (address >= 0x1800000 && address <= 0x1FFFFFF)
            return 0;
        if (address >= 0x2000000 && address <= 0x3FFFFFF)
            return cartridge.Cs0.ReadLong(address);
        if (address >= 0x4000000 && address <= 0x4FFFFFF)
            return cartridge.Cs1.ReadLong(address);
        if (address >= 0x5800000 && address <= 0x58FFFFF)
            return peripherals.Ygr is SaturnYgrBus ygr ? ygr.ABusReadLong(address) : peripherals.Cs2.ReadLong(address);
        if (address >= 0x5A00000 && address <= 0x5AFFFFF)
            return peripherals.SoundRam.ReadLong(address);
        if (address >= 0x5B00000 && address <= 0x5BFFFFF)
            return peripherals.Scsp.ReadLong(address);
        if (address >= 0x5C00000 && address <= 0x5C7FFFF)
            return peripherals.Vdp1.RamReadLong(address);
        if (address >= 0x5C80000 && address <= 0x5CFFFFF)
            return peripherals.Vdp1.FrameBufferReadLong(address);
        if (address >= 0x5D00000 && address <= 0x5D7FFFF)
            return peripherals.Vdp1.ReadLong(address);
        if (address >= 0x5E00000 && address <= 0x5EFFFFF)
            return peripherals.Vdp2.RamReadLong(address);
        if (address >= 0x5F00000 && address <= 0x5F7FFFF)
            return peripherals.Vdp2.ColorRamReadLong(address);
        if (address >= 0x5F80000 && address <= 0x5FBFFFF)
            return peripherals.Vdp2.ReadLong(address);
        if (address >= 0x5FE0000 && address <= 0x5FEFFFF)
            return peripherals.Scu.ReadLong(address);
        if (address >= 0x6000000 && address <= 0x7FFFFFF)
            return HighWramMemoryReadLong(address);

        return 0;
    }

}
