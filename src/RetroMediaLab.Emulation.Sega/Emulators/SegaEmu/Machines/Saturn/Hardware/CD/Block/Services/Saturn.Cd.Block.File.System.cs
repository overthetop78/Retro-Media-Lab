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

    private void SetupFileInfoTransfer(uint fileIndex)
    {
        ref DirectoryRecord record = ref Area.Files[fileIndex];
        BinaryPrimitives.WriteUInt32BigEndian(Area.TransferFileInfo, record.Lba);
        BinaryPrimitives.WriteUInt32BigEndian(Area.TransferFileInfo.AsSpan(4), record.Size);
        Area.TransferFileInfo[8] = record.FileUnitSize;
        Area.TransferFileInfo[9] = record.InterleaveGapSize;
        Area.TransferFileInfo[10] = record.Xa.FileNumber;
        Area.TransferFileInfo[11] = (byte)((record.Flags & 0x02) | ((record.Xa.Attributes >> 8) & 0xF8));
    }

    private static int CopyDirectoryRecord(ReadOnlySpan<byte> buffer, ref DirectoryRecord record)
    {
        record = default;
        const int fixedLength = 33;
        if (buffer.Length < fixedLength || buffer[0] < fixedLength || buffer[0] > buffer.Length)
            return -1;

        buffer = buffer[..buffer[0]];
        if (buffer[32] > buffer.Length - fixedLength)
            return -1;

        int offset = 0;
        record.RecordSize = buffer[offset++];
        record.XaRecordSize = buffer[offset++];

        record.Lba = BitConverter.ToUInt32(buffer[(offset + (BitConverter.IsLittleEndian ? 0 : 4))..]);
        offset += 8;
        record.Size = BitConverter.ToUInt32(buffer[(offset + (BitConverter.IsLittleEndian ? 0 : 4))..]);
        offset += 8;

        record.DateYear = buffer[offset++];
        record.DateMonth = buffer[offset++];
        record.DateDay = buffer[offset++];
        record.DateHour = buffer[offset++];
        record.DateMinute = buffer[offset++];
        record.DateSecond = buffer[offset++];
        record.GmtOffset = buffer[offset++];
        record.Flags = buffer[offset++];
        record.FileUnitSize = buffer[offset++];
        record.InterleaveGapSize = buffer[offset++];

        record.VolumeSequenceNumber = BitConverter.ToUInt16(buffer[(offset + (BitConverter.IsLittleEndian ? 0 : 2))..]);
        offset += 4;
        record.NameLength = buffer[offset++];
        Span<byte> name = record.Name;
        buffer.Slice(offset, Math.Min(record.NameLength, name.Length)).CopyTo(name);
        offset += record.NameLength;
        offset += 1 - record.NameLength % 2;

        if (record.RecordSize - offset >= 14 && buffer[offset + 6] == (byte)'X' && buffer[offset + 7] == (byte)'A')
        {
            record.Xa.GroupId = BitConverter.ToUInt16(buffer[offset..]);
            offset += 2;
            record.Xa.UserId = BitConverter.ToUInt16(buffer[offset..]);
            offset += 2;
            record.Xa.Attributes = BinaryPrimitives.ReadUInt16BigEndian(buffer[offset..]);
            offset += 2;
            record.Xa.Signature = BitConverter.ToUInt16(buffer[offset..]);
            offset += 2;
            record.Xa.FileNumber = buffer[offset++];
            Span<byte> reserved = record.Xa.Reserved;
            buffer.Slice(offset, 5).CopyTo(reserved);
        }

        return 0;
    }

    private int ReadFileSystem(int filterNumber, uint fileId, bool isOffset)
    {
        Partition? partition;
        _fileInfoValid = false;

        DisconnectFilterInput(filterNumber);
        Filter filter = Area.Filters[filterNumber];
        Area.CdDeviceOutput = filter;
        Area.CdDeviceOutputNumber = (byte)filterNumber;
        filter.TrueConnection = (byte)filterNumber;
        filter.FalseConnection = 0xFF;
        byte xaFileNumber;
        if (isOffset)
        {
            if (Area.CurrentDirectorySector == 0)
                return -1;

            Area.CurrentDirectoryFileIdOffset = fileId - 2;
            xaFileNumber = Area.Files[0].Xa.FileNumber;
        }
        else
        {
            if (fileId == 0xFFFFFF)
            {
                if (Area.RootDirectoryRecord.RecordSize == 0)
                {
                    filter.Fad = 0;
                    filter.Range = 0;
                    filter.Mode = 0;
                }

                for (uint fad = 166; Area.RootDirectoryRecord.RecordSize == 0; fad++)
                {
                    partition = ReadUnfilteredSector(fad);
                    if (partition is null)
                        return -2;

                    int blockIndex = partition.BlockCount - 1;
                    Block block = partition.Blocks[blockIndex]!;
                    ReadOnlySpan<byte> userData = block.Data.AsSpan(0, block.Size);
                    byte type = userData[0];
                    bool valid = userData.Slice(1, 5).SequenceEqual("CD001"u8) && type != 0xFF;
                    if (valid && type == 1)
                        CopyDirectoryRecord(userData[0x9C..], ref Area.RootDirectoryRecord);

                    partition.Size -= block.Size;
                    FreeBlock(block);
                    partition.Blocks[blockIndex] = null;
                    partition.BlockNumbers[blockIndex] = 0xFF;
                    SortBlocks(partition);
                    partition.BlockCount--;

                    if (!valid || (type == 1 && Area.RootDirectoryRecord.RecordSize == 0))
                        return -2;
                }

                Area.CurrentDirectorySector = Area.RootDirectoryRecord.Lba;
                Area.CurrentDirectorySize = Area.RootDirectoryRecord.Size;
                Area.CurrentDirectoryFileIdOffset = 0;
                xaFileNumber = Area.RootDirectoryRecord.Xa.FileNumber;
            }
            else
            {
                if (Area.CurrentDirectorySector == 0)
                    return -1;

                uint fileIndex = fileId < 2 ? fileId : unchecked(fileId - Area.CurrentDirectoryFileIdOffset);
                ref DirectoryRecord record = ref Area.Files[fileIndex];
                Area.CurrentDirectorySector = unchecked(record.Lba - 150);
                Area.CurrentDirectorySize = record.Size;
                Area.CurrentDirectoryFileIdOffset = 0;
                xaFileNumber = record.Xa.FileNumber;
            }
        }

        _connections.ClearCdda();
        ClearSelectorPartition(Area.Partitions[filterNumber]);
        filter.Fad = Area.CurrentDirectorySector + 150;
        filter.Range = (uint)(((ulong)Area.CurrentDirectorySize + 2047) >> 11);
        filter.Mode = 0x40;
        filter.FileId = xaFileNumber;
        filter.Channel = 0;
        filter.SubmodeValue = filter.SubmodeMask = 0;
        filter.CodingInfoValue = filter.CodingInfoMask = 0;

        Array.Clear(Area.Files);
        Area.FileCount = 0;
        Area.FileInfoMore = false;
        uint firstFileId = Area.CurrentDirectoryFileIdOffset + 2;
        uint recordNumber = 0;
        uint directoryLba = Area.CurrentDirectorySector;
        uint remainingBytes = Area.CurrentDirectorySize;
        while (remainingBytes != 0 && !Area.FileInfoMore)
        {
            partition = ReadUnfilteredSector(directoryLba + 150);
            if (partition is null)
                return -2;

            int blockIndex = partition.BlockCount - 1;
            Block block = partition.Blocks[blockIndex]!;
            int sectorBytes = (int)Math.Min(remainingBytes, 2048u);
            ReadOnlySpan<byte> work = block.Data.AsSpan(0, block.Size)[..sectorBytes];
            bool invalidRecord = false;
            for (int offset = 0; offset < work.Length;)
            {
                int recordSize = work[offset];
                if (recordSize == 0)
                {
                    offset++;
                    continue;
                }

                if (recordNumber < 2 || recordNumber >= firstFileId)
                {
                    if (Area.FileCount == MaxFiles)
                    {
                        Area.FileInfoMore = true;
                        break;
                    }

                    ref DirectoryRecord record = ref Area.Files[Area.FileCount];
                    if (CopyDirectoryRecord(work[offset..], ref record) != 0)
                    {
                        invalidRecord = true;
                        break;
                    }
                    record.Lba += 150;
                    Area.FileCount++;
                }

                offset += recordSize;
                recordNumber++;
            }

            partition.Size -= block.Size;
            FreeBlock(block);
            partition.Blocks[blockIndex] = null;
            partition.BlockNumbers[blockIndex] = 0xFF;
            SortBlocks(partition);
            partition.BlockCount--;
            if (invalidRecord)
                return -2;
            directoryLba++;
            remainingBytes -= (uint)sectorBytes;
        }

        _fileInfoValid = true;
        return 0;
    }

    private void ChangeDirectory()
    {
        int filterNumber = _executingCommandData[2] >> 8;
        uint fileId = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];
        uint fileIndex = fileId < 2 ? fileId : unchecked(fileId - Area.CurrentDirectoryFileIdOffset);
        if (filterNumber >= MaxSelectors
            || (fileId != 0xFFFFFF && (!_fileInfoValid
                || fileIndex >= Area.FileCount || (fileId >= 2 && fileIndex < 2)
                || (Area.Files[fileIndex].Flags & 2) == 0)))
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        if (fileId == 0)
        {
            ReportCdStatus(Area.Status);
            SetHirq(HirqCmok);
            Area.CommandExecutionTiming = CdClocksToMicroseconds(400);
            Area.DelayedHirq = HirqEfls;
            return;
        }

        if (ReadFileSystem(filterNumber, fileId, false) != 0)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEfls);
            return;
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEfls);
    }

    private void ReadDirectory()
    {
        int filterNumber = _executingCommandData[2] >> 8;
        uint fileId = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];
        if (fileId < 2)
            fileId = 2;

        if (filterNumber >= MaxSelectors || !_fileInfoValid)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        if (ReadFileSystem(filterNumber, fileId, true) != 0)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok | HirqEfls);
            return;
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEfls);
    }

    private void GetFileSystemScope()
    {
        if (!_fileInfoValid)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        uint firstFileId = Area.FileCount > 2 ? Area.CurrentDirectoryFileIdOffset + 2 : 0;
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = Area.FileCount > 2 ? (ushort)(Area.FileCount - 2) : (ushort)0;
        Area.Reg.Cr3 = (ushort)((Area.FileInfoMore ? 0u : 0x100u) | (firstFileId >> 16));
        Area.Reg.Cr4 = unchecked((ushort)firstFileId);
        SetHirq(HirqCmok);
    }

    private void GetFileInfo()
    {
        uint fileId = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];
        bool allFiles = fileId == 0xFFFFFF;
        uint fileIndex = fileId < 2 ? fileId : unchecked(fileId - Area.CurrentDirectoryFileIdOffset);
        if (!_fileInfoValid || (allFiles && Area.FileCount <= 2) || (!allFiles
            && (fileIndex >= Area.FileCount || (fileId >= 2 && fileIndex < 2))))
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        if (!allFiles)
            SetupFileInfoTransfer(fileIndex);

        Area.TransferCount = 0;
        Area.CdWordNumber = 0;
        Area.InfoTransferType = allFiles ? 2 : 1;
        Area.TransferFileInfoByteCount = allFiles ? (uint)(Area.FileCount - 2) * 12 : 12;
        Area.Reg.Cr1 = (ushort)((Area.Status | StatusTransfer) << 8);
        Area.Reg.Cr2 = (ushort)(Area.TransferFileInfoByteCount / 2);
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok);
        Area.CommandExecutionTiming = CdClocksToMicroseconds(128);
        Area.DelayedHirq = HirqDrdy;
    }

    private void ReadFile()
    {
        uint offset = ((uint)(_executingCommandData[0] & 0xFF) << 16) | _executingCommandData[1];
        int filterNumber = _executingCommandData[2] >> 8;
        uint fileId = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];
        uint fileIndex = fileId < 2 ? fileId : unchecked(fileId - Area.CurrentDirectoryFileIdOffset);
        if (filterNumber >= MaxSelectors || !_fileInfoValid || GetMediaDriveStatus() is not (0 or 1)
            || fileIndex >= Area.FileCount || (fileId >= 2 && fileIndex < 2)
            || Area.Files[fileIndex].RecordSize == 0)
        {
            ReportCdStatus(StatusReject);
            SetHirq(HirqCmok);
            return;
        }

        ref DirectoryRecord record = ref Area.Files[fileIndex];
        uint startFad = (record.Lba + offset) & 0xFFFFFF;
        uint size = unchecked(((record.Size + 2047) >> 11) - offset);
        _connections.ClearCdda();

        Partition partition = Area.Partitions[filterNumber];
        for (int i = 0; i < partition.BlockCount; i++)
        {
            FreeBlock(partition.Blocks[i]);
            partition.Blocks[i] = null;
            partition.BlockNumbers[i] = 0xFF;
        }
        partition.BlockCount = 0;
        partition.Size = -1;

        DisconnectFilterInput(filterNumber);
        Filter filter = Area.Filters[filterNumber];
        Area.CdDeviceOutput = filter;
        Area.CdDeviceOutputNumber = (byte)filterNumber;
        filter.TrueConnection = (byte)filterNumber;
        filter.FalseConnection = 0xFF;
        filter.Fad = startFad;
        filter.Range = size;
        filter.Mode = 0x41;
        filter.FileId = record.Xa.FileNumber;
        filter.Channel = 0;
        filter.SubmodeValue = filter.SubmodeMask = 0;
        filter.CodingInfoValue = filter.CodingInfoMask = 0;

        Area.MaxRepeat = 0;
        Area.PlayFad = startFad;
        Area.PlayEndFad = (startFad + size) & 0x7FFFFF;
        Area.Options = 8;
        Area.PlayType = PlayTypeFile;

        ReportCdStatus(Area.Status);
        _seekOriginFad = Area.Fad == uint.MaxValue ? 0 : Area.Fad;
        Area.RepeatCount = 0;
        _seekToPlayback = true;
        _initialSeekPhase = InitialSeekPhase.Position;
        _initialSeekMicroseconds = CdClocksToMicroseconds(500);
        Area.IsAudio = 0;
        Area.Status = StatusBusy;
        SetHirq(HirqCmok);
    }

    private void AbortFile()
    {
        _initialSeekPhase = InitialSeekPhase.None;
        if ((Area.Status & 0xF) != StatusOpen && (Area.Status & 0xF) != StatusNoDisc)
            Area.Status = StatusPause;

        Area.OneSectorStored = false;
        Area.DataTransferType = TransferInvalid;
        Area.CdWordNumber = 0;
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEfls);
    }

}
