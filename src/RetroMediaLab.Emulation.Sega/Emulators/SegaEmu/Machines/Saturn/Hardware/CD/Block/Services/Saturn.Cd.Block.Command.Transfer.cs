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

    private void GetBufferSize()
    {
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = unchecked((ushort)Area.FreeBlockCount);
        Area.Reg.Cr3 = MaxSelectors << 8;
        Area.Reg.Cr4 = MaxBlocks;
        SetHirq(HirqCmok);
    }

    private void GetSectorNumber()
    {
        int bufferNumber = _executingCommandData[2] >> 8;
        if (bufferNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        Partition partition = Area.Partitions[bufferNumber];
        Area.Reg.Cr4 = partition.Size == -1 ? (ushort)0 : partition.BlockCount;
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0;
        Area.Reg.Cr3 = 0;
        SetHirq(HirqCmok | HirqDrdy);
    }

    private void CalculateActualSize()
    {
        ushort sectorOffset = _executingCommandData[1];
        int bufferNumber = _executingCommandData[2] >> 8;
        ushort sectorCount = _executingCommandData[3];
        if (bufferNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        Area.CalculatedSize = 0;
        Partition partition = Area.Partitions[bufferNumber];
        if (partition.Size != 0 && sectorOffset < partition.Blocks.Length)
        {
            for (int i = 0; i < sectorCount; i++)
            {
                if (partition.Blocks[sectorOffset] is Block block)
                    Area.CalculatedSize += (uint)(block.Size / 2);
            }
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEsel);
    }

    private void GetActualSize()
    {
        Area.Reg.Cr1 = (ushort)(((uint)Area.Status << 8) | ((Area.CalculatedSize >> 16) & 0xFF));
        Area.Reg.Cr2 = unchecked((ushort)Area.CalculatedSize);
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok | HirqEsel);
    }

    private void GetSectorInfo()
    {
        int sectorNumber = _executingCommandData[1] & 0xFF;
        int bufferNumber = _executingCommandData[2] >> 8;
        if (bufferNumber < MaxSelectors)
        {
            Partition partition = Area.Partitions[bufferNumber];
            if (sectorNumber < partition.BlockCount)
            {
                Block block = partition.Blocks[sectorNumber]!;
                uint fad = block.Fad;
                Area.Reg.Cr1 = (ushort)(((uint)Area.Status << 8) | ((fad >> 16) & 0xFF));
                Area.Reg.Cr2 = unchecked((ushort)fad);
                Area.Reg.Cr3 = (ushort)((block.FileNumber << 8) | block.ChannelNumber);
                Area.Reg.Cr4 = (ushort)((block.Submode << 8) | block.CodingInfo);
                SetHirq(HirqCmok | HirqEsel);
                return;
            }
        }

        Area.Reg.Cr1 = (ushort)((StatusReject << 8) | (Area.Reg.Cr1 & 0xFF));
        SetHirq(HirqCmok | HirqEsel);
    }

    private void ExecuteFadSearch()
    {
        int offset = _executingCommandData[1];
        int partitionNumber = _executingCommandData[2] >> 8;
        uint targetAddress = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];

        if (partitionNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        Partition partition = Area.Partitions[partitionNumber];
        if (offset == 0xFFFF)
            offset = partition.BlockCount - 1;

        if (offset < 0 || offset >= partition.BlockCount)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        Area.FadSearchSector = 0xFFFF;
        Area.FadSearchPartition = (byte)partitionNumber;
        Area.FadSearchAddress = 0;
        bool matchMade = false;

        for (int sector = offset; sector < partition.BlockCount; sector++)
        {
            uint address = partition.Blocks[sector]!.Fad;
            if (address <= targetAddress && (!matchMade || address > Area.FadSearchAddress))
            {
                Area.FadSearchSector = (ushort)sector;
                Area.FadSearchAddress = address;
                matchMade = true;
            }
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
        Area.CommandExecutionTiming = (300u * 1_000_000 + CdClockHz - 1) / CdClockHz;
        Area.DelayedHirq = HirqEsel;
    }

    private void GetFadSearchResults()
    {
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = Area.FadSearchSector;
        Area.Reg.Cr3 = (ushort)(((uint)Area.FadSearchPartition << 8) | (Area.FadSearchAddress >> 16));
        Area.Reg.Cr4 = unchecked((ushort)Area.FadSearchAddress);
        SetHirq(HirqCmok);
    }

    private void SetSectorLength()
    {
        int getLength = _executingCommandData[0] & 0xFF;
        int putLength = _executingCommandData[1] >> 8;
        switch (getLength)
        {
            case 0: Area.GetSectorSize = 2048; break;
            case 1: Area.GetSectorSize = 2336; break;
            case 2: Area.GetSectorSize = 2340; break;
            case 3: Area.GetSectorSize = 2352; break;
        }

        switch (putLength)
        {
            case 0: Area.PutSectorSize = 2048; break;
            case 1: Area.PutSectorSize = 2336; break;
            case 2: Area.PutSectorSize = 2340; break;
            case 3: Area.PutSectorSize = 2352; break;
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEsel);
    }

    private static bool CalculateSectorOffsetNumber(Partition partition, ref uint sectorOffset, ref uint sectorCount)
    {
        uint blockCount = partition.BlockCount;
        if (blockCount == 0)
            return false;

        if (sectorOffset == 0xFFFF)
            sectorOffset = blockCount - 1;

        if (sectorOffset >= blockCount)
            return false;

        uint available = blockCount - sectorOffset;
        if (sectorCount == 0xFFFF)
            sectorCount = available;

        return sectorCount != 0 && sectorCount <= available;
    }

    private void GetSectorData()
    {
        uint sectorOffset = _executingCommandData[1];
        int bufferNumber = _executingCommandData[2] >> 8;
        uint sectorCount = _executingCommandData[3];

        if (bufferNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        Partition partition = Area.Partitions[bufferNumber];
        if (!CalculateSectorOffsetNumber(partition, ref sectorOffset, ref sectorCount))
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        BeginSectorReadTransfer(bufferNumber, (int)sectorOffset, (int)sectorCount, TransferGetSector);
    }

    private void DeleteSectorData()
    {
        uint sectorOffset = _executingCommandData[1];
        int bufferNumber = _executingCommandData[2] >> 8;
        uint sectorCount = _executingCommandData[3];

        if (bufferNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        Partition partition = Area.Partitions[bufferNumber];
        if (!CalculateSectorOffsetNumber(partition, ref sectorOffset, ref sectorCount))
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        for (uint i = sectorOffset; i < unchecked(sectorOffset + sectorCount); i++)
        {
            partition.Size -= partition.Blocks[i]!.Size;
            FreeBlock(partition.Blocks[i]);
            partition.Blocks[i] = null;
            partition.BlockNumbers[i] = 0xFF;
        }

        SortBlocks(partition);
        partition.BlockCount = unchecked((byte)(partition.BlockCount - (byte)sectorCount));

        if (Area.FreeBlockCount == MaxBlocks)
            Area.OneSectorStored = false;

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEhst);
    }

    private void GetThenDeleteSectorData()
    {
        uint sectorOffset = _executingCommandData[1];
        int bufferNumber = _executingCommandData[2] >> 8;
        uint sectorCount = _executingCommandData[3];

        if (bufferNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        Partition partition = Area.Partitions[bufferNumber];
        if (!CalculateSectorOffsetNumber(partition, ref sectorOffset, ref sectorCount))
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        BeginSectorReadTransfer(bufferNumber, (int)sectorOffset, (int)sectorCount, TransferGetDeleteSector);
    }

    private void BeginSectorReadTransfer(int bufferNumber, int offset, int count, int type)
    {
        Area.CdWordNumber = 0;
        Area.DataTransferType = type;
        Area.DataTransferPartitionNumber = (byte)bufferNumber;
        Area.DataTransferSectorPosition = (ushort)offset;
        Area.DataTransferOffset = 0;
        Area.DataTransferredSectorCount = 0;
        Area.DataSectorsToTransfer = (ushort)count;

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqDrdy | HirqEhst);
    }

    private void PutSectorData()
    {
        int bufferNumber = _executingCommandData[2] >> 8;
        uint sectorCount = _executingCommandData[3];
        if (bufferNumber >= MaxSelectors)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        if (sectorCount > Area.FreeBlockCount)
        {
            SetHirq(HirqCmok | HirqEhst);
            return;
        }

        Partition partition = Area.Partitions[bufferNumber];
        partition.Size = 0;
        for (uint i = 0; i < sectorCount; i++)
        {
            int index = partition.BlockCount;
            Block block = AllocateBlock(ref partition.BlockNumbers[index], (int)Area.PutSectorSize)!;
            partition.Blocks[index] = block;
            block.Fad = i;
            partition.BlockCount++;
            partition.Size += (int)Area.PutSectorSize;
        }

        Area.CdWordNumber = 0;
        Area.DataTransferType = TransferPutSector;
        Area.DataTransferPartitionNumber = (byte)bufferNumber;
        Area.DataTransferSectorPosition = 0;
        Area.DataTransferOffset = 0;
        Area.DataTransferredSectorCount = 0;
        Area.DataSectorsToTransfer = (ushort)sectorCount;
        SetHirq(HirqCmok | HirqDrdy);
    }

    private void DisconnectFilterInput(int filterNumber)
    {
        if (Area.CdDeviceOutputNumber == filterNumber)
        {
            Area.CdDeviceOutput = null;
            Area.CdDeviceOutputNumber = 0xFF;
        }

        foreach (Filter filter in Area.Filters)
        {
            if (filter.FalseConnection == filterNumber)
                filter.FalseConnection = 0xFF;
        }
    }

    private int FindSectorPartition(int filterNumber, Block block, out byte lastBuffer)
    {
        lastBuffer = 0xFF;
        for (int remaining = MaxSelectors; remaining > 0 && filterNumber < MaxSelectors; remaining--)
        {
            Filter filter = Area.Filters[filterNumber];
            if (MatchesSectorFilter(filter, block))
            {
                lastBuffer = filter.TrueConnection;
                return lastBuffer;
            }

            filterNumber = filter.FalseConnection;
            lastBuffer = filter.FalseConnection;
        }

        return 0xFF;
    }

    private void RouteSectorBlock(int filterNumber, byte blockNumber)
    {
        Block block = Area.Blocks[blockNumber];
        int partitionNumber = FindSectorPartition(filterNumber, block, out _);
        if (partitionNumber >= MaxSelectors)
        {
            FreeBlock(block);
            return;
        }

        Partition destination = Area.Partitions[partitionNumber];
        if (destination.Size == -1)
            destination.Size = 0;

        int position = destination.BlockCount++;
        destination.Blocks[position] = block;
        destination.BlockNumbers[position] = blockNumber;
        destination.Size += block.Size;
    }

    private Block? GetTransferBlock() =>
        Area.Partitions[Area.DataTransferPartitionNumber].Blocks[Area.DataTransferredSectorCount];

    private void DeleteTransferredSectors()
    {
        Partition partition = Area.Partitions[Area.DataTransferPartitionNumber];
        int end = Area.DataTransferSectorPosition + Area.DataSectorsToTransfer;
        for (int i = Area.DataTransferSectorPosition; i < end; i++)
        {
            FreeBlock(partition.Blocks[i]);
            partition.Blocks[i] = null;
            partition.BlockNumbers[i] = 0xFF;
        }

        SortBlocks(partition);
        partition.Size = unchecked(partition.Size - (int)Area.CdWordNumber);
        partition.BlockCount = unchecked((byte)(partition.BlockCount - Area.DataSectorsToTransfer));
    }

    private void CopySectorData()
    {
        if (!GetSectorCopyRange(out Partition source, out int filterNumber, out uint offset, out uint count))
            return;

        if (count > Area.FreeBlockCount)
        {
            ReportCdStatus((byte)(Area.Status | StatusWait));
            SetHirq(HirqCmok);
            return;
        }

        DisconnectFilterInput(filterNumber);

        for (uint i = 0; i < count; i++)
        {
            Block original = source.Blocks[offset + i]!;
            byte blockNumber = 0xFF;
            Block copy = AllocateBlock(ref blockNumber, original.Size)!;
            original.Data.CopyTo(copy.Data, 0);
            copy.Fad = original.Fad;
            copy.IsMode2 = original.IsMode2;
            copy.ChannelNumber = original.ChannelNumber;
            copy.FileNumber = original.FileNumber;
            copy.Submode = original.Submode;
            copy.CodingInfo = original.CodingInfo;
            RouteSectorBlock(filterNumber, blockNumber);
        }

        ReportSectorCopyCompletion();
    }

    private void MoveSectorData()
    {
        if (!GetSectorCopyRange(out Partition source, out int filterNumber, out uint offset, out uint count))
            return;

        DisconnectFilterInput(filterNumber);

        int sourceIndex = (int)offset;
        for (uint i = 0; i < count; i++)
        {
            Block block = source.Blocks[sourceIndex]!;
            byte blockNumber = source.BlockNumbers[sourceIndex];
            source.BlockCount--;
            int trailingCount = source.BlockCount - sourceIndex;
            Array.Copy(source.Blocks, sourceIndex + 1, source.Blocks, sourceIndex, trailingCount);
            Array.Copy(source.BlockNumbers, sourceIndex + 1, source.BlockNumbers, sourceIndex, trailingCount);
            source.Blocks[source.BlockCount] = null;
            source.BlockNumbers[source.BlockCount] = 0xFF;
            source.Size -= block.Size;

            RouteSectorBlock(filterNumber, blockNumber);
        }

        ReportSectorCopyCompletion();
    }

    private void ReportSectorCopyCompletion()
    {
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
        Area.CommandExecutionTiming = (300u * 1_000_000 + CdClockHz - 1) / CdClockHz;
        Area.DelayedHirq = Area.FreeBlockCount == 0 ? (ushort)(HirqBful | HirqEcpy) : HirqEcpy;
    }

    private bool GetSectorCopyRange(out Partition source, out int filterNumber, out uint offset, out uint count)
    {
        int sourceNumber = _executingCommandData[2] >> 8;
        filterNumber = _executingCommandData[0] & 0xFF;
        offset = _executingCommandData[1];
        count = _executingCommandData[3];

        if (sourceNumber >= MaxSelectors || filterNumber >= MaxSelectors)
        {
            source = null!;
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return false;
        }

        source = Area.Partitions[sourceNumber];
        if (!CalculateSectorOffsetNumber(source, ref offset, ref count))
        {
            ReportCdStatus((byte)(Area.Status | StatusWait));
            SetHirq(HirqCmok);
            return false;
        }

        return true;
    }

    private void GetCopyError()
    {
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0;
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok);
    }

}
