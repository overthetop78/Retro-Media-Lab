using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using Block = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState.Block;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

internal sealed partial class SaturnCdBlock
{

    public int ChangeMedia(string? cdPath)
    {
        int coreId = cdPath is null ? SaturnCdInterface.Dummy : SaturnCdInterface.Iso;
        int result = ChangeCdCore(coreId, cdPath, initializing: false);
        if (result != 0)
            return result;

        if (!_mediaTrayOpen)
            SetMediaTrayOpen(true);

        if (cdPath is not null)
        {
            SetMediaTrayOpen(false);
            RefreshMediaToc();
        }

        return 0;
    }

    private void SetMediaTrayOpen(bool open)
    {
        _mediaTrayOpen = open;
        if (!open || _systemResetMicroseconds != 0)
            return;

        Area.SaturnAuthentication = 0;
        _authenticatingDisc = false;
        _driveStartupMicroseconds = 0;
        _initialSeekPhase = InitialSeekPhase.None;
        _ejectPhase = EjectPhase.DiscChanged;
        _ejectMicroseconds = CdClocksToMicroseconds(1000);
    }

    private uint AdvanceEjection(uint timing)
    {
        while (_ejectPhase != EjectPhase.None && timing >= _ejectMicroseconds)
        {
            timing -= _ejectMicroseconds;
            switch (_ejectPhase)
            {
                case EjectPhase.DiscChanged:
                    Array.Fill(Area.Toc, uint.MaxValue);
                    Area.RootDirectoryRecord = default;
                    Area.CurrentDirectorySector = 0;
                    _fileInfoValid = false;
                    Area.Status = StatusOpen;
                    Area.Fad = uint.MaxValue;
                    Area.ControlAddress = Area.Track = Area.Index = 0xFF;
                    Area.RepeatCount = 0x7F;
                    Area.DiskChanged = 1;
                    Area.IsAudio = 0;
                    _playbackPositionFad = _subcodeRelativeFad = null;
                    SetTiming(0);
                    SetHirq(HirqDchg);
                    _ejectPhase = EjectPhase.FileSystemEnd;
                    _ejectMicroseconds = CdClocksToMicroseconds(4000);
                    break;
                case EjectPhase.FileSystemEnd:
                    SetHirq(HirqEfls);
                    _ejectPhase = EjectPhase.Waiting;
                    _ejectMicroseconds = CdClocksToMicroseconds(1);
                    break;
                case EjectPhase.Waiting:
                    if (GetMediaDriveStatus() is 0 or 1)
                    {
                        Area.Status = StatusBusy;
                        _driveStartupMicroseconds = 1_000_000;
                        _ejectPhase = EjectPhase.None;
                    }
                    else
                    {
                        _ejectMicroseconds = CdClocksToMicroseconds(1000);
                    }
                    break;
            }
        }

        if (_ejectPhase == EjectPhase.None)
            return timing;

        _ejectMicroseconds -= timing;
        return 0;
    }

    public void RefreshMediaToc() => Area.CdInterface!.ReadToc(Area.Toc);

    internal int GetMediaDriveStatus() => _mediaTrayOpen ? 3 : Area.CdInterface!.GetStatus();

    private Partition? ReadUnfilteredSector(uint fad)
    {
        if (Area.CdDeviceOutput is not { } filter || Area.BufferFull != 0)
            return null;

        Partition partition = GetPartition(filter);
        Block work = Area.WorkBlock;
        if (Area.CdInterface!.ReadSectorFad(fad, work.Data) == 0)
            return null;

        int blockIndex = partition.BlockCount;
        Block? block = AllocateBlock(ref partition.BlockNumbers[blockIndex], (int)Area.GetSectorSize);
        if (block is null)
            return null;

        switch (Area.GetSectorSize)
        {
            case 2048:
                if (work.Data[0xF] == 0x02)
                {
                    if ((work.Data[0x12] & 0x20) == 0)
                    {
                        work.Data.AsSpan(24, 2048).CopyTo(block.Data);
                        work.Size = 2048;
                    }
                    else
                    {
                        work.Data.AsSpan(24, 2324).CopyTo(block.Data);
                        work.Size = 2324;
                    }
                }
                else
                {
                    work.Data.AsSpan(16, 2048).CopyTo(block.Data);
                    work.Size = 2048;
                }
                break;
            case 2336:
                work.Data.AsSpan(16, 2336).CopyTo(block.Data);
                work.Size = 2336;
                break;
            case 2340:
                work.Data.AsSpan(12, 2340).CopyTo(block.Data);
                work.Size = 2340;
                break;
            case 2352:
                work.Size = 2352;
                break;
        }

        block.Fad = fad;
        block.FileNumber = block.ChannelNumber = block.Submode = block.CodingInfo = 0;
        ReadOnlySpan<byte> syncHeader = [0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0];
        block.IsMode2 = work.Data.AsSpan(0, 12).SequenceEqual(syncHeader) && work.Data[0xF] == 0x02;
        if (block.IsMode2)
        {
            block.FileNumber = work.Data[0x10];
            block.ChannelNumber = work.Data[0x11];
            block.Submode = work.Data[0x12];
            block.CodingInfo = work.Data[0x13];
        }

        work.Fad = fad;
        partition.Blocks[blockIndex] = block;
        if (partition.Size == -1)
            partition.Size = 0;
        partition.Size += block.Size;
        partition.BlockCount++;
        return partition;
    }

    private int ReadFilteredSector(uint fad, out Partition? partition)
    {
        ReadOnlySpan<byte> syncHeader = [0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0];
        Span<byte> q = stackalloc byte[12];
        if (Area.CdDeviceOutput is not null && Area.BufferFull == 0)
        {
            Block work = Area.WorkBlock;
            if (Area.CdInterface!.ReadSectorFad(fad, work.Data) == 0)
            {
                partition = null;
                return -2;
            }

            work.Size = (int)Area.GetSectorSize;
            work.Fad = fad;
            UpdatePlaybackPosition(fad, work.Data.AsSpan(2352, 96), q);
            bool isAudio = !work.Data.AsSpan(0, 12).SequenceEqual(syncHeader);
            work.IsMode2 = !isAudio && work.Data[0xF] == 0x02;

            Area.IsAudio = isAudio ? 1 : 0;
            SetTiming(1);

            if (isAudio)
            {
                _connections.ReceiveCdda(work.Data);
                partition = null;
                return 0;
            }
            else if (work.IsMode2)
            {
                if ((work.Data[0x12] & 0x20) != 0)
                    work.Size = 2324;

                work.FileNumber = work.Data[0x10];
                work.ChannelNumber = work.Data[0x11];
                work.Submode = work.Data[0x12];
                work.CodingInfo = work.Data[0x13];
            }

            partition = FilterData(Area.CdDeviceOutputNumber);
            return 0;
        }

        partition = null;
        return -1;
    }

    public byte GetInitialProgram(bool autoRegion)
    {
        byte region = 0;
        Area.CdDeviceOutput = Area.Filters[0];
        Area.CdDeviceOutputNumber = 0;

        Partition? partition = ReadUnfilteredSector(150);
        if (partition is not null)
        {
            Block block = partition.Blocks[partition.BlockCount - 1]!;
            ReadOnlySpan<byte> buffer = block.Data.AsSpan(0, block.Size);
            if (buffer[..15].SequenceEqual("SEGA SEGASATURN"u8))
            {
                InitialProgram ip = _initialProgram!;
                buffer[..16].CopyTo(ip.System);
                ip.System[16] = 0;
                buffer.Slice(0x10, 16).CopyTo(ip.Company);
                ip.Company[16] = 0;
                ScanInitialProgramToken(buffer.Slice(0x20, 10), ip.ItemNumber);
                buffer.Slice(0x2A, 6).CopyTo(ip.Version);
                ip.Version[6] = 0;

                ip.Date[0] = buffer[0x34];
                ip.Date[1] = buffer[0x35];
                ip.Date[2] = (byte)'/';
                ip.Date[3] = buffer[0x36];
                ip.Date[4] = buffer[0x37];
                ip.Date[5] = (byte)'/';
                buffer.Slice(0x30, 4).CopyTo(ip.Date.AsSpan(6));
                ip.Date[10] = 0;

                ScanInitialProgramToken(buffer.Slice(0x38, 8), ip.CdInfo);
                ScanInitialProgramToken(buffer.Slice(0x40, 16), ip.Region);
                ScanInitialProgramToken(buffer.Slice(0x50, 16), ip.Peripheral);
                buffer.Slice(0x60, 112).CopyTo(ip.GameName);
                ip.GameName[112] = 0;

                ip.IpSize = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xE0..]);
                ip.MasterSh2Stack = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xE8..]);
                ip.SlaveSh2Stack = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xEC..]);
                ip.FirstProgramAddress = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xF0..]);
                ip.FirstProgramSize = BinaryPrimitives.ReadUInt32BigEndian(buffer[0xF4..]);

                if (ip.MasterSh2Stack == 0)
                    ip.MasterSh2Stack = 0x06002000;
                if ((ip.MasterSh2Stack & 0x80000000) != 0)
                    ip.MasterSh2Stack = 0x06000000 + (ip.MasterSh2Stack & 0xFFFF);
                if (ip.SlaveSh2Stack == 0)
                    ip.SlaveSh2Stack = 0x06001000;
                if ((ip.SlaveSh2Stack & 0x80000000) != 0)
                    ip.SlaveSh2Stack = 0x06000000 + (ip.SlaveSh2Stack & 0xFFFF);

                if (autoRegion)
                {
                    region = DetectInitialProgramRegion(buffer.Slice(0x40, 16));
                    if (region == 0)
                    {
                        switch (ip.Region[0])
                        {
                            case (byte)'J': region = 1; break;
                            case (byte)'T': region = 2; break;
                            case (byte)'U': region = 4; break;
                            case (byte)'B': region = 5; break;
                            case (byte)'K': region = 6; break;
                            case (byte)'A': region = 0xA; break;
                            case (byte)'E': region = 0xC; break;
                            case (byte)'L': region = 0xD; break;
                        }
                    }
                }
            }

            partition.Size -= block.Size;
            FreeBlock(block);
            partition.Blocks[partition.BlockCount - 1] = null;
            partition.BlockNumbers[partition.BlockCount - 1] = 0xFF;
            SortBlocks(partition);
            partition.BlockCount--;
        }

        return region;
    }

    private byte DetectInitialProgramRegion(ReadOnlySpan<byte> headerRegions)
    {
        Span<byte> raw = stackalloc byte[2448];
        if (Area.CdInterface!.ReadSectorFad(151, raw) == 0 || raw[15] is not (1 or 2))
            return 0;

        int dataOffset = raw[15] == 1 ? 16 : 24;
        ReadOnlySpan<byte> securityRegions = raw.Slice(dataOffset + 0x600, 8 * 32);
        ReadOnlySpan<byte> letters = "UJKEBTAL"u8;
        ReadOnlySpan<byte> regionIds = [4, 1, 6, 0xC, 5, 2, 0xA, 0xD];
        Span<byte> expected = stackalloc byte[32];
        BinaryPrimitives.WriteUInt32BigEndian(expected, 0xA00E0009);

        for (int i = 0; i < letters.Length; i++)
        {
            byte letter = letters[i];
            if (!headerRegions.Contains(letter))
                continue;

            ReadOnlySpan<byte> regionText = letter switch
            {
                (byte)'U' => "For USA and CANADA."u8,
                (byte)'J' => "For JAPAN."u8,
                (byte)'K' => "For KOREA."u8,
                (byte)'E' => "For EUROPE."u8,
                (byte)'B' => "For BRAZIL."u8,
                (byte)'T' => "For TAIWAN and PHILIPINES."u8,
                (byte)'A' => "For ASIA PAL area."u8,
                (byte)'L' => "For LATIN AMERICA."u8,
                _ => default,
            };

            expected[4..].Fill(0x20);
            regionText.CopyTo(expected[4..]);
            for (int offset = 0; offset < securityRegions.Length; offset += 32)
            {
                if (securityRegions.Slice(offset, 32).SequenceEqual(expected))
                    return regionIds[i];
            }
        }

        return 0;
    }

    private static void ScanInitialProgramToken(ReadOnlySpan<byte> source, Span<byte> destination)
    {
        int start = 0;
        while (start < source.Length && IsInitialProgramSpace(source[start]))
            start++;

        int end = start;
        while (end < source.Length && source[end] != 0 && !IsInitialProgramSpace(source[end]))
            end++;

        if (end > start)
        {
            int length = Math.Min(end - start, destination.Length - 1);
            source.Slice(start, length).CopyTo(destination);
            destination[length] = 0;
        }
    }

    private static bool IsInitialProgramSpace(byte character) => character == 32 || character is >= 9 and <= 13;

    public byte GetRegionId() => GetInitialProgram(true);

}
