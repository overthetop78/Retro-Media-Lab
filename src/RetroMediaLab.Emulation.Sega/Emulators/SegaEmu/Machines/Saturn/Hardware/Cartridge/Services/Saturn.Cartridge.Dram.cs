using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private byte DRAM8MBITCs0ReadByte(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04: // Dram area
                return ReadByteBigEndian(_dram, address & 0x7FFFF);
            case 0x06: // Dram area
                return ReadByteBigEndian(_dram, 0x80000 | (address & 0x7FFFF));
            default:   // The rest doesn't matter
                break;
        }

        return 0xFF;
    }

    private ushort DRAM8MBITCs0ReadWord(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04: // Dram area
                return ReadWordBigEndian(_dram, address & 0x7FFFF);
            case 0x06: // Dram area
                return ReadWordBigEndian(_dram, 0x80000 | (address & 0x7FFFF));
            default:   // The rest doesn't matter
                break;
        }

        return 0xFFFF;
    }

    private uint DRAM8MBITCs0ReadLong(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04: // Dram area
                return ReadLongBigEndian(_dram, address & 0x7FFFF);
            case 0x06: // Dram area
                return ReadLongBigEndian(_dram, 0x80000 | (address & 0x7FFFF));
            default:   // The rest doesn't matter
                break;
        }

        return 0xFFFFFFFF;
    }

    private void DRAM8MBITCs0WriteByte(TSh2 sh, uint address, byte value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04: // Dram area
                WriteByteBigEndian(_dram, address & 0x7FFFF, value);
                break;
            case 0x06: // Dram area
                WriteByteBigEndian(_dram, 0x80000 | (address & 0x7FFFF), value);
                break;
            default:   // The rest doesn't matter
                break;
        }
    }

    private void DRAM8MBITCs0WriteWord(TSh2 sh, uint address, ushort value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04: // Dram area
                WriteWordBigEndian(_dram, address & 0x7FFFF, value);
                break;
            case 0x06: // Dram area
                WriteWordBigEndian(_dram, 0x80000 | (address & 0x7FFFF), value);
                break;
            default:   // The rest doesn't matter
                break;
        }
    }

    private void DRAM8MBITCs0WriteLong(TSh2 sh, uint address, uint value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04: // Dram area
                WriteLongBigEndian(_dram, address & 0x7FFFF, value);
                break;
            case 0x06: // Dram area
                WriteLongBigEndian(_dram, 0x80000 | (address & 0x7FFFF), value);
                break;
            default:   // The rest doesn't matter
                break;
        }
    }

    private byte DRAM32MBITCs0ReadByte(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Dram area
                return ReadByteBigEndian(_dram, address & 0x3FFFFF);
            default:   // The rest doesn't matter
                break;
        }

        return 0xFF;
    }

    private ushort DRAM32MBITCs0ReadWord(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                return ReadWordBigEndian(_dram, address & 0x3FFFFF);
            default:   // The rest doesn't matter
                break;
        }

        return 0xFFFF;
    }

    private uint DRAM32MBITCs0ReadLong(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                return ReadLongBigEndian(_dram, address & 0x3FFFFF);
            default:   // The rest doesn't matter
                break;
        }

        return 0xFFFFFFFF;
    }

    private void DRAM32MBITCs0WriteByte(TSh2 sh, uint address, byte value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                WriteByteBigEndian(_dram, address & 0x3FFFFF, value);
                break;
            default:   // The rest doesn't matter
                break;
        }
    }

    private void DRAM32MBITCs0WriteWord(TSh2 sh, uint address, ushort value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                WriteWordBigEndian(_dram, address & 0x3FFFFF, value);
                break;
            default:   // The rest doesn't matter
                break;
        }
    }

    private void DRAM32MBITCs0WriteLong(TSh2 sh, uint address, uint value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                WriteLongBigEndian(_dram, address & 0x3FFFFF, value);
                break;
            default:   // The rest doesn't matter
                break;
        }
    }

}
