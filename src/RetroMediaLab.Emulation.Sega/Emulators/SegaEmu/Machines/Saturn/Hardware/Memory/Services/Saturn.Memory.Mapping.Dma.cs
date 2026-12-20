using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{
    private uint AccessDma(Action<uint, ushort> captureMaster, Action<uint, ushort> captureSlave,
        Peripherals peripherals, (Sh2MemoryHandlers Cs0, Sh2MemoryHandlers Cs1, Sh2MemoryHandlers Cs2) cartridge,
        uint address, uint data, bool read, int size)
    {
        address &= 0x0FFFFFFF;

        if (address <= 0x00FFFFF)
        {
            // BIOS
            if (read)
            {
                if (size == 0)
                    return BiosRomMemoryReadByte(address);
                else if (size == 1)
                    return BiosRomMemoryReadWord(address);
                else
                    return BiosRomMemoryReadLong(address);
            }
            else
            {
                if (size == 0)
                    BiosRomMemoryWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    BiosRomMemoryWriteWord(address, unchecked((ushort)data));
                else
                    BiosRomMemoryWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x0100000 and <= 0x017FFFF)
        {
            // SMPC
            if (read)
            {
                if (size == 0)
                    return peripherals.Smpc.ReadByte(address);
                else if (size == 1)
                    return peripherals.Smpc.ReadWord(address);
                else
                    return peripherals.Smpc.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Smpc.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Smpc.WriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Smpc.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x0180000 and <= 0x01FFFFF)
        {
            // Backup RAM
            if (read)
            {
                if (size == 0)
                    return BupRamMemoryReadByte(address);
                else if (size == 1)
                    return BupRamMemoryReadWord(address);
                else
                    return BupRamMemoryReadLong(address);
            }
            else
            {
                if (size == 0)
                    BupRamMemoryWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    BupRamMemoryWriteWord(address, unchecked((ushort)data));
                else
                    BupRamMemoryWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x0200000 and <= 0x02FFFFF)
        {
            // Low work RAM
            if (read)
            {
                if (size == 0)
                    return LowWramMemoryReadByte(address);
                else if (size == 1)
                    return LowWramMemoryReadWord(address);
                else
                    return LowWramMemoryReadLong(address);
            }
            else
            {
                if (size == 0)
                    LowWramMemoryWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    LowWramMemoryWriteWord(address, unchecked((ushort)data));
                else
                    LowWramMemoryWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x1000000 and <= 0x17FFFFF)
        {
            // Slave SH-2 input capture
            if (!read && size == 1)
                captureSlave(0, 0);
            return 0;
        }
        else if (address is >= 0x1800000 and <= 0x1FFFFFF)
        {
            // Master SH-2 input capture
            if (!read && size == 1)
                captureMaster(0, 0);
            return 0;
        }
        else if (address is >= 0x2000000 and <= 0x3FFFFFF)
        {
            // Cartridge CS0
            if (read)
            {
                if (size == 0)
                    return cartridge.Cs0.ReadByte(address);
                else if (size == 1)
                    return cartridge.Cs0.ReadWord(address);
                else
                    return cartridge.Cs0.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    cartridge.Cs0.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    cartridge.Cs0.WriteWord(address, unchecked((ushort)data));
                else
                    cartridge.Cs0.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x4000000 and <= 0x4FFFFFF)
        {
            // Cartridge CS1
            if (read)
            {
                if (size == 0)
                    return cartridge.Cs1.ReadByte(address);
                else if (size == 1)
                    return cartridge.Cs1.ReadWord(address);
                else
                    return cartridge.Cs1.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    cartridge.Cs1.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    cartridge.Cs1.WriteWord(address, unchecked((ushort)data));
                else
                    cartridge.Cs1.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5000000 and <= 0x57FFFFF)
        {
            // Dummy
        }
        else if (address is >= 0x5800000 and <= 0x58FFFFF)
        {
            // CD block CS2
            if (peripherals.Ygr is { } ygr)
            {
                if (read)
                {
                    if (size == 0)
                        return cartridge.Cs2.ReadByte(address);
                    else if (size == 1)
                        return ygr.ABusReadWord(address);
                    else
                        return ygr.ABusReadLong(address);
                }
                else
                {
                    if (size == 0)
                        cartridge.Cs2.WriteByte(address, unchecked((byte)data));
                    else if (size == 1)
                        ygr.ABusWriteWord(address, unchecked((ushort)data));
                    else
                        ygr.ABusWriteLong(address, data);
                    return 0;
                }
            }
            else
            {
                if (read)
                {
                    if (size == 0)
                        return cartridge.Cs2.ReadByte(address);
                    else if (size == 1)
                        return peripherals.Cs2.ReadWord(address);
                    else
                        return peripherals.Cs2.ReadLong(address);
                }
                else
                {
                    if (size == 0)
                        cartridge.Cs2.WriteByte(address, unchecked((byte)data));
                    else if (size == 1)
                        peripherals.Cs2.WriteWord(address, unchecked((ushort)data));
                    else
                        peripherals.Cs2.WriteLong(address, data);
                    return 0;
                }
            }
        }
        else if (address is >= 0x5A00000 and <= 0x5AFFFFF)
        {
            // Sound RAM
            if (read)
            {
                if (size == 0)
                    return peripherals.SoundRam.ReadByte(address);
                else if (size == 1)
                    return peripherals.SoundRam.ReadWord(address);
                else
                    return peripherals.SoundRam.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.SoundRam.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.SoundRam.WriteWord(address, unchecked((ushort)data));
                else
                    peripherals.SoundRam.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5B00000 and <= 0x5BFFFFF)
        {
            // SCSP registers
            if (read)
            {
                if (size == 0)
                    return peripherals.Scsp.ReadByte(address);
                else if (size == 1)
                    return peripherals.Scsp.ReadWord(address);
                else
                    return peripherals.Scsp.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Scsp.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Scsp.WriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Scsp.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5C00000 and <= 0x5C7FFFF)
        {
            // VDP1 RAM
            if (read)
            {
                if (size == 0)
                    return peripherals.Vdp1.RamReadByte(address);
                else if (size == 1)
                    return peripherals.Vdp1.RamReadWord(address);
                else
                    return peripherals.Vdp1.RamReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Vdp1.RamWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Vdp1.RamWriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Vdp1.RamWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5C80000 and <= 0x5CFFFFF)
        {
            // VDP1 framebuffer
            if (read)
            {
                if (size == 0)
                    return peripherals.Vdp1.FrameBufferReadByte(address);
                else if (size == 1)
                    return peripherals.Vdp1.FrameBufferReadWord(address);
                else
                    return peripherals.Vdp1.FrameBufferReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Vdp1.FrameBufferWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Vdp1.FrameBufferWriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Vdp1.FrameBufferWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5D00000 and <= 0x5D7FFFF)
        {
            // VDP1 registers
            if (read)
            {
                if (size == 0)
                    return peripherals.Vdp1.ReadByte(address);
                else if (size == 1)
                    return peripherals.Vdp1.ReadWord(address);
                else
                    return peripherals.Vdp1.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Vdp1.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Vdp1.WriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Vdp1.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5E00000 and <= 0x5EFFFFF)
        {
            // VDP2 RAM
            if (read)
            {
                if (size == 0)
                    return peripherals.Vdp2.RamReadByte(address);
                else if (size == 1)
                    return peripherals.Vdp2.RamReadWord(address);
                else
                    return peripherals.Vdp2.RamReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Vdp2.RamWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Vdp2.RamWriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Vdp2.RamWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5F00000 and <= 0x5F7FFFF)
        {
            // VDP2 color RAM
            if (read)
            {
                if (size == 0)
                    return peripherals.Vdp2.ColorRamReadByte(address);
                else if (size == 1)
                    return peripherals.Vdp2.ColorRamReadWord(address);
                else
                    return peripherals.Vdp2.ColorRamReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Vdp2.ColorRamWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Vdp2.ColorRamWriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Vdp2.ColorRamWriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5F80000 and <= 0x5FBFFFF)
        {
            // VDP2 registers
            if (read)
            {
                if (size == 0)
                    return peripherals.Vdp2.ReadByte(address);
                else if (size == 1)
                    return peripherals.Vdp2.ReadWord(address);
                else
                    return peripherals.Vdp2.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Vdp2.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Vdp2.WriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Vdp2.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x5FE0000 and <= 0x5FEFFFF)
        {
            // SCU registers
            if (read)
            {
                if (size == 0)
                    return peripherals.Scu.ReadByte(address);
                else if (size == 1)
                    return peripherals.Scu.ReadWord(address);
                else
                    return peripherals.Scu.ReadLong(address);
            }
            else
            {
                if (size == 0)
                    peripherals.Scu.WriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    peripherals.Scu.WriteWord(address, unchecked((ushort)data));
                else
                    peripherals.Scu.WriteLong(address, data);
                return 0;
            }
        }
        else if (address is >= 0x6000000 and <= 0x7FFFFFF)
        {
            // High work RAM
            if (read)
            {
                if (size == 0)
                    return HighWramMemoryReadByte(address);
                else if (size == 1)
                    return HighWramMemoryReadWord(address);
                else
                    return HighWramMemoryReadLong(address);
            }
            else
            {
                if (size == 0)
                    HighWramMemoryWriteByte(address, unchecked((byte)data));
                else if (size == 1)
                    HighWramMemoryWriteWord(address, unchecked((ushort)data));
                else
                    HighWramMemoryWriteLong(address, data);
                return 0;
            }
        }

        System.Diagnostics.Debug.Assert(false, "Unhandled SH-2 DMA address.");
        return 0;
    }

}
