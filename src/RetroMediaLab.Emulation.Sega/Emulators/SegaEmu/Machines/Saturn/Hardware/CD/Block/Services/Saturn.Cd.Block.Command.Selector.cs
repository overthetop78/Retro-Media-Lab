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

    private void ResetSelector()
    {
        byte flags = unchecked((byte)_executingCommandData[0]);
        if (flags == 0)
        {
            int bufferNumber = _executingCommandData[2] >> 8;
            if (bufferNumber < MaxSelectors)
                ClearSelectorPartition(Area.Partitions[bufferNumber]);

            if (Area.FreeBlockCount > 0)
                Area.BufferFull = 0;
            if (Area.FreeBlockCount == MaxBlocks)
                Area.OneSectorStored = false;
            if (Area.FreeBlockCount == MaxBlocks || Area.DataTransferPartitionNumber == bufferNumber)
                Area.DataTransferType = TransferInvalid;
        }
        else
        {
            if ((flags & 0x80) != 0)
            {
                for (int i = 0; i < MaxSelectors; i++)
                    Area.Filters[i].FalseConnection = 0xFF;
            }

            if ((flags & 0x40) != 0)
            {
                for (int i = 0; i < MaxSelectors; i++)
                    Area.Filters[i].TrueConnection = (byte)i;
            }

            if ((flags & 0x10) != 0)
            {
                for (int i = 0; i < MaxSelectors; i++)
                    ResetFilterConditions(Area.Filters[i]);
            }

            if ((flags & 4) != 0)
            {
                Area.BufferFull = 0;
                for (int i = 0; i < MaxSelectors; i++)
                {
                    Partition partition = Area.Partitions[i];
                    partition.Size = -1;
                    partition.BlockCount = 0;
                    for (int j = 0; j < MaxBlocks; j++)
                    {
                        partition.Blocks[j] = null;
                        partition.BlockNumbers[j] = 0xFF;
                    }
                }

                for (int i = 0; i < MaxBlocks; i++)
                {
                    Area.Blocks[i].Size = -1;
                    Array.Clear(Area.Blocks[i].Data, 0, 2352);
                }

                Area.OneSectorStored = false;
                Area.DataTransferType = TransferInvalid;
            }
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEsel);
    }

    private void ClearSelectorPartition(Partition partition)
    {
        for (int i = 0; i < partition.BlockCount; i++)
        {
            FreeBlock(partition.Blocks[i]);
            partition.Blocks[i] = null;
            partition.BlockNumbers[i] = 0xFF;
        }

        partition.Size = -1;
        partition.BlockCount = 0;
    }

}
