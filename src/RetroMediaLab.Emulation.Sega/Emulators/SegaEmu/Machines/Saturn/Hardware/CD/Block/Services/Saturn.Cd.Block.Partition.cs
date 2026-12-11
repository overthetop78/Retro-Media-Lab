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

    private static void SortBlocks(Partition partition)
    {
        int to = 0;
        for (int from = 0; from < MaxBlocks; from++)
        {
            if (partition.Blocks[from] is not null)
            {
                if (to != from)
                {
                    partition.Blocks[to] = partition.Blocks[from];
                    partition.BlockNumbers[to] = partition.BlockNumbers[from];
                }

                to++;
            }
        }

        for (; to < MaxBlocks; to++)
        {
            partition.Blocks[to] = null;
            partition.BlockNumbers[to] = 0xFF;
        }
    }

    private Partition GetPartition(Filter filter) => Area.Partitions[filter.TrueConnection];

    private Partition? FilterData(int filterNumber)
    {
        Block work = Area.WorkBlock;
        int partitionNumber = FindSectorPartition(filterNumber, work, out byte lastBuffer);
        Area.LastBuffer = lastBuffer;
        if (partitionNumber >= MaxSelectors)
            return null;

        Partition partition = Area.Partitions[partitionNumber];

        int index = partition.BlockCount;
        Block? block = AllocateBlock(ref partition.BlockNumbers[index], (int)Area.GetSectorSize);
        partition.Blocks[index] = block;
        if (block is null)
            return null;

        block.Size = work.Size;
        block.Fad = work.Fad;
        block.IsMode2 = work.IsMode2;
        block.ChannelNumber = work.ChannelNumber;
        block.FileNumber = work.FileNumber;
        block.Submode = work.Submode;
        block.CodingInfo = work.CodingInfo;

        switch (work.Size)
        {
            case 2048:
                work.Data.AsSpan(work.Data[0xF] == 0x02 ? 24 : 16, work.Size).CopyTo(block.Data);
                break;
            case 2324:
                work.Data.AsSpan(24, work.Size).CopyTo(block.Data);
                break;
            case 2336:
                work.Data.AsSpan(16, work.Size).CopyTo(block.Data);
                break;
            case 2340:
                work.Data.AsSpan(12, work.Size).CopyTo(block.Data);
                break;
            case 2352:
                work.Data.AsSpan(0, work.Size).CopyTo(block.Data);
                break;
        }

        if (partition.Size == -1)
            partition.Size = 0;
        partition.Size += block.Size;
        partition.BlockCount++;
        return partition;
    }

}
