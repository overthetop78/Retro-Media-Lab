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

    public void WriteByte<TSh2>(SaturnCartridge<TSh2> cartridge, TSh2 sh, uint address, byte value)
    {
        cartridge.WriteCs2Byte(sh, address, value);
    }

    public void WriteWord(uint address, ushort value)
    {
        address &= 0xFFFFF;
        switch (address)
        {
            case 0x90008:
            case 0x9000A:
                Area.Reg.Hirq &= value;
                UpdateInterruptLine();
                return;
            case 0x9000C:
            case 0x9000E:
                Area.Reg.HirqMask = value;
                UpdateInterruptLine();
                return;
            case 0x90018:
            case 0x9001A:
                Area.Status &= unchecked((byte)~StatusPeriodic);
                Area.Command = 1;
                Area.Reg.Cr1 = value;
                return;
            case 0x9001C:
            case 0x9001E:
                Area.Reg.Cr2 = value;
                return;
            case 0x90020:
            case 0x90022:
                Area.Reg.Cr3 = value;
                return;
            case 0x90024:
            case 0x90026:
                Area.Reg.Cr4 = value;
                SetCommandTiming((byte)(Area.Reg.Cr1 >> 8));
                return;
            case 0x90028:
            case 0x9002A:
                Area.Reg.MpegRgb = value;
                return;
        }
    }

    public void WriteLong(uint address, uint value)
    {
        if ((address & 0xFFFFF) != 0x18000
            || Area.DataTransferType != TransferPutSector
            || Area.DataTransferredSectorCount >= Area.DataSectorsToTransfer)
            return;

        Block? block = GetTransferBlock();
        if (block is null)
            return;

        BinaryPrimitives.WriteUInt32BigEndian(block.Data.AsSpan(Area.DataTransferOffset), value);
        Area.CdWordNumber += 4;
        Area.DataTransferOffset += 4;
        if (Area.DataTransferOffset >= block.Size)
        {
            int modeOffset = block.Size switch
            {
                2352 => 15,
                2340 => 3,
                _ => -1,
            };
            if (modeOffset >= 0 && block.Data[modeOffset] == 0x02)
            {
                block.IsMode2 = true;
                block.FileNumber = block.Data[modeOffset + 1];
                block.ChannelNumber = block.Data[modeOffset + 2];
                block.Submode = block.Data[modeOffset + 3];
                block.CodingInfo = block.Data[modeOffset + 4];
            }

            Area.DataTransferOffset = 0;
            Area.DataTransferredSectorCount++;
            if (Area.DataTransferredSectorCount >= Area.DataSectorsToTransfer)
                SetHirq(HirqEhst);
        }
    }

}
