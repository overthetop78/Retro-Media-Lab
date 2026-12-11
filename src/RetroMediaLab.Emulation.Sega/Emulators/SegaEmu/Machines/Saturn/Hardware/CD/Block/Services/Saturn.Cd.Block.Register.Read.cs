using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using Block = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState.Block;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

internal sealed partial class SaturnCdBlock
{

    private static bool IsCdRegister(uint register) =>
        register is 0x90008 or 0x9000C or 0x90018 or 0x9001C or 0x90020 or 0x90024 or 0x90028;

    public byte ReadByte<TSh2>(SaturnCartridge<TSh2> cartridge, TSh2 sh, uint address)
    {
        return cartridge.ReadCs2Byte(sh, address);
    }

    public ushort ReadWord(uint address)
    {
        ushort value = 0;
        address &= 0xFFFFF;
        if (_systemResetMicroseconds != 0 && address is >= 0x90018 and <= 0x90026)
            return 0;

        switch (address)
        {
            case 0x90008:
            case 0x9000A:
                value = Area.Reg.Hirq;

                if (Area.BufferFull != 0)
                    value |= HirqBful;
                else
                    value &= unchecked((ushort)~HirqBful);

                if (Area.DiskChanged != 0)
                    value |= HirqDchg;
                else
                    value &= unchecked((ushort)~HirqDchg);

                if (Area.OneSectorStored)
                    value |= HirqCsct;
                else
                    value &= unchecked((ushort)~HirqCsct);

                Area.Reg.Hirq = value;
                UpdateInterruptLine();
                return value;

            case 0x9000C:
            case 0x9000E: return Area.Reg.HirqMask;
            case 0x90018:
            case 0x9001A: return Area.Reg.Cr1;
            case 0x9001C:
            case 0x9001E: return Area.Reg.Cr2;
            case 0x90020:
            case 0x90022: return Area.Reg.Cr3;
            case 0x90024:
            case 0x90026:
                Area.Command = 0;
                return Area.Reg.Cr4;
            case 0x90028:
            case 0x9002A: return Area.Reg.MpegRgb;
            case 0x98000:
                switch (Area.InfoTransferType)
                {
                    case 0:
                        value = Area.TransferCount % 4 == 0
                            ? (ushort)(Area.Toc[Area.TransferCount >> 2] >> 16)
                            : unchecked((ushort)Area.Toc[Area.TransferCount >> 2]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 0xCC * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 1:
                        value = (ushort)((Area.TransferFileInfo[Area.TransferCount] << 8) |
                            Area.TransferFileInfo[Area.TransferCount + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 0x6 * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 2:
                        if (Area.TransferCount % (0x6 * 2) == 0)
                            SetupFileInfoTransfer(2 + Area.TransferCount / (0x6 * 2));
                        value = (ushort)((Area.TransferFileInfo[Area.TransferCount % (0x6 * 2)] << 8) |
                            Area.TransferFileInfo[Area.TransferCount % (0x6 * 2) + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= Area.TransferFileInfoByteCount)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 3:
                        value = (ushort)((Area.TransferSubcodeQ[Area.TransferCount] << 8) |
                            Area.TransferSubcodeQ[Area.TransferCount + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 5 * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 4:
                        value = (ushort)((Area.TransferSubcodeRw[Area.TransferCount] << 8) |
                            Area.TransferSubcodeRw[Area.TransferCount + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 12 * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;
                }
                break;
        }

        return value;
    }

    public uint ReadLong(uint address)
    {
        address &= 0xFFFFF;
        if (address == 0x18000)
        {
            if (Area.DataTransferType != TransferInvalid)
            {
                if (Area.DataTransferredSectorCount < Area.DataSectorsToTransfer)
                {
                    Block? block = GetTransferBlock();
                    if (block is null || block.Size < 0)
                        return 0;

                    ReadOnlySpan<byte> sector = block.Data.AsSpan(0, block.Size);
                    uint value = BinaryPrimitives.ReadUInt32BigEndian(sector[Area.DataTransferOffset..]);
                    Area.CdWordNumber += 4;
                    Area.DataTransferOffset += 4;
                    if (Area.DataTransferOffset >= sector.Length)
                    {
                        Area.DataTransferOffset = 0;
                        Area.DataTransferredSectorCount++;
                    }

                    return value;
                }

                if (Area.DataTransferType == TransferGetDeleteSector)
                {
                    Area.DataTransferType = TransferInvalid;
                    DeleteTransferredSectors();
                }
            }

            return 0;
        }

        if (!IsCdRegister(address))
            return 0;

        ushort register = ReadWord(address);
        if (address == 0x90024)
            Area.Command = 0;
        return ((uint)register << 16) | register;
    }

}
