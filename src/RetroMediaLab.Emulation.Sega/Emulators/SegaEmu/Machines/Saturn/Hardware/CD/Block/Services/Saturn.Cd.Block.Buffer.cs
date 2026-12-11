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

    public void RapidCopyT1(Span<byte> destination, uint count)
    {
        if (Area.DataTransferType != TransferInvalid)
        {
            while (count > 0 && Area.DataTransferredSectorCount < Area.DataSectorsToTransfer)
            {
                Block? block = GetTransferBlock();
                if (block is null || block.Size < 0)
                    break;
                ReadOnlySpan<byte> sector = block.Data.AsSpan(0, block.Size);
                int copy = (int)Math.Min((uint)(sector.Length - Area.DataTransferOffset), count * 4);
                sector.Slice(Area.DataTransferOffset, copy).CopyTo(destination);
                destination = destination[copy..];
                count -= (uint)copy / 4;
                Area.DataTransferOffset += copy;
                Area.CdWordNumber += (uint)copy;

                if (Area.DataTransferOffset >= sector.Length)
                {
                    Area.DataTransferOffset = 0;
                    Area.DataTransferredSectorCount++;
                }
            }

            if (Area.DataTransferType == TransferGetDeleteSector
                && Area.DataTransferredSectorCount >= Area.DataSectorsToTransfer)
            {
                DeleteTransferredSectors();
                Area.DataTransferType = TransferInvalid;
            }
        }

        if (count > 0)
            destination[..(int)(count * 4)].Fill(0xCD);
    }

    public void RapidCopyT2(Span<byte> destination, uint count)
    {
        if (Area.DataTransferType != TransferInvalid)
        {
            while (count > 0 && Area.DataTransferredSectorCount < Area.DataSectorsToTransfer)
            {
                Block? block = GetTransferBlock();
                if (block is null || block.Size < 0)
                    break;
                ReadOnlySpan<byte> sector = block.Data.AsSpan(0, block.Size);
                int copy = (int)Math.Min((uint)(sector.Length - Area.DataTransferOffset), count * 4);
                ReadOnlySpan<byte> source = sector[Area.DataTransferOffset..];
                int offset = 0;
                for (; offset <= copy - 16; offset += 16)
                {
                    uint word0 = BinaryPrimitives.ReadUInt32BigEndian(source[offset..]);
                    uint word1 = BinaryPrimitives.ReadUInt32BigEndian(source[(offset + 4)..]);
                    uint word2 = BinaryPrimitives.ReadUInt32BigEndian(source[(offset + 8)..]);
                    uint word3 = BinaryPrimitives.ReadUInt32BigEndian(source[(offset + 12)..]);
                    WriteLongWordSwapped(destination, (uint)offset, word0);
                    WriteLongWordSwapped(destination, (uint)(offset + 4), word1);
                    WriteLongWordSwapped(destination, (uint)(offset + 8), word2);
                    WriteLongWordSwapped(destination, (uint)(offset + 12), word3);
                }

                for (; offset < copy; offset += 4)
                    WriteLongWordSwapped(destination, (uint)offset, BinaryPrimitives.ReadUInt32BigEndian(source[offset..]));

                destination = destination[copy..];
                count -= (uint)copy / 4;
                Area.DataTransferOffset += copy;
                Area.CdWordNumber += (uint)copy;

                if (Area.DataTransferOffset >= sector.Length)
                {
                    Area.DataTransferOffset = 0;
                    Area.DataTransferredSectorCount++;
                }
            }

            if (Area.DataTransferType == TransferGetDeleteSector
                && Area.DataTransferredSectorCount >= Area.DataSectorsToTransfer)
            {
                DeleteTransferredSectors();
                Area.DataTransferType = TransferInvalid;
            }
        }

        if (count > 0)
            destination[..(int)(count * 4)].Fill(0xCD);
    }

    private Block? AllocateBlock(ref byte blockNumber, int sectorSize)
    {
        for (int i = 0; i < 200; i++)
        {
            Block block = Area.Blocks[i];
            if (block.Size == -1)
            {
                Area.FreeBlockCount--;
                if (Area.FreeBlockCount <= 0)
                    Area.BufferFull = 1;

                block.Size = sectorSize;
                block.IsMode2 = false;
                blockNumber = (byte)i;
                return block;
            }
        }

        Area.BufferFull = 1;
        return null;
    }

    private void FreeBlock(Block? block)
    {
        if (block is null)
            return;

        block.Size = -1;
        Area.FreeBlockCount++;
        Area.BufferFull = 0;
        Area.Reg.Hirq &= unchecked((ushort)~HirqBful);
        UpdateInterruptLine();
    }

}
