using System.IO;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed partial class SaturnCartridge<TSh2>
{

    private byte AR4MCs0ReadByte(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x00:
            {
                if ((address & 0x80000) == 0) // EEPROM
        return FlashCs0ReadByte(address, ReadFlashRomByte);
                break;
            }
            case 0x01:
            {
                break;
            }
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

    private ushort AR4MCs0ReadWord(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x00:
            {
                if ((address & 0x80000) == 0) // EEPROM
        return FlashCs0ReadWord(address, ReadFlashRomByte);
                break;
            }
            case 0x01:
            {
                break;
            }
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                return ReadWordBigEndian(_dram, address & 0x3FFFFF);
            case 0x12:
            case 0x1E:
                return 0xFFFD;
            case 0x13:
            case 0x16:
            case 0x17:
            case 0x1A:
            case 0x1B:
            case 0x1F:
                return 0xFFFD;
            default:   // The rest doesn't matter
                break;
        }

        return 0xFFFF;
    }

    private uint AR4MCs0ReadLong(TSh2 sh, uint address)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x00:
            {
                if ((address & 0x80000) == 0) // EEPROM
        return FlashCs0ReadLong(address, ReadFlashRomByte);
                break;
            }
            case 0x01:
            {
                break;
            }
            case 0x04:
            case 0x05:
            case 0x06:
            case 0x07: // Ram cart area
                return ReadLongBigEndian(_dram, address & 0x3FFFFF);
            case 0x12:
            case 0x1E:
                return 0xFFFDFFFD;
            case 0x13:
            case 0x16:
            case 0x17:
            case 0x1A:
            case 0x1B:
            case 0x1F:
                return 0xFFFDFFFD;
            default:   // The rest doesn't matter
                break;
        }

        return 0xFFFFFFFF;
    }

    private void AR4MCs0WriteByte(TSh2 sh, uint address, byte value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x00:
            {
                if ((address & 0x80000) == 0) // EEPROM
        FlashCs0WriteByte(address, value, WriteFlashRomByte);
                break;
            }
            case 0x01:
            {
                break;
            }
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

    private void AR4MCs0WriteWord(TSh2 sh, uint address, ushort value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x00:
            {
                if ((address & 0x80000) == 0) // EEPROM
        FlashCs0WriteWord(address, value, WriteFlashRomByte);
                break;
            }
            case 0x01:
            {
                break;
            }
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

    private void AR4MCs0WriteLong(TSh2 sh, uint address, uint value)
    {
        address &= 0x1FFFFFF;

        switch (address >> 20)
        {
            case 0x00:
            {
                if ((address & 0x80000) == 0) // EEPROM
        FlashCs0WriteLong(address, value, WriteFlashRomByte);
                break;
            }
            case 0x01:
            {
                break;
            }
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
