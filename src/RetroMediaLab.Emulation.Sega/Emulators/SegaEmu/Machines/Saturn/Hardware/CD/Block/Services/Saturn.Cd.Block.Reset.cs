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

    public void Reset()
    {
        _connections.ClearCdda();
        Array.Clear(_executingCommandData);
        _systemResetMicroseconds = 0;
        _driveStartupMicroseconds = 0;
        _ejectPhase = EjectPhase.None;
        _ejectMicroseconds = 0;
        _initialSeekPhase = InitialSeekPhase.None;
        _initialSeekMicroseconds = 0;
        _playbackPositionFad = null;
        _subcodeRelativeFad = null;
        Array.Clear(Area.TransferSubcodeQ);
        switch (GetMediaDriveStatus())
        {
            case 0:
            case 1:
                Area.Status = StatusPause;
                Area.Fad = 150;
                Area.Options = 0;
                Area.RepeatCount = 0;
                Area.ControlAddress = 0x41;
                Area.Track = 1;
                Area.Index = 1;
                break;

            case 2:
                Area.Status = StatusNoDisc;
                Area.Fad = 0xFFFFFFFF;
                Area.Options = 0xFF;
                Area.RepeatCount = 0xFF;
                Area.ControlAddress = 0xFF;
                Area.Track = 0xFF;
                Area.Index = 0xFF;
                break;

            case 3:
                Area.Status = StatusOpen;
                Area.Fad = 0xFFFFFFFF;
                Area.Options = 0xFF;
                Area.RepeatCount = 0xFF;
                Area.ControlAddress = 0xFF;
                Area.Track = 0xFF;
                Area.Index = 0xFF;
                break;
        }

        Area.InfoTransferType = -1;
        Area.DataTransferType = TransferInvalid;
        Area.TransferCount = 0;
        Area.CdWordNumber = 0;
        Area.GetSectorSize = Area.PutSectorSize = 2048;
        Area.DiskChanged = 1;
        Area.BufferFull = 0;
        Area.IsAudio = 0;

        Area.Reg.Cr1 = 'C';
        Area.Reg.Cr2 = ('D' << 8) | 'B';
        Area.Reg.Cr3 = ('L' << 8) | 'O';
        Area.Reg.Cr4 = ('C' << 8) | 'K';
        Area.Reg.Hirq = 0xFFFF;
        Area.Reg.HirqMask = 0xFFFF;

        Area.PlayFad = 0xFFFFFFFF;
        Area.PlayEndFad = 0xFFFFFFFF;
        Area.PlayType = 0;
        Area.MaxRepeat = 0;
        Area.SaturnAuthentication = 0;
        _authenticatingDisc = false;
        Area.MpegAuthentication = 0;

        ResetSelectorsAndBuffers();
        Array.Fill(Area.Toc, 0xFFFFFFFFu);
        ResetDirectoryAndSearch();

        Area.Command = 0;
        Area.StatusCycles = 0;
        Area.StatusTiming = 1000000;
        Area.PeriodicCycles = 0;
        Area.CommandTiming = 0;
        Area.CommandExecutionTiming = 0;
        Area.DelayedHirq = 0;
        SetTiming(0);

        Area.MpegConnections[0] = new MpegConnection { AudioBuffer = 0xFF, VideoBuffer = 0xFF };
        Area.MpegConnections[1] = new MpegConnection { AudioBuffer = 0xFF, VideoBuffer = 0xFF };
        Area.MpegStreams[0] = default;
        Area.MpegStreams[1] = default;
    }

    private void ResetSelectorsAndBuffers()
    {
        for (int i = 0; i < MaxSelectors; i++)
        {
            Filter filter = Area.Filters[i];
            filter.Fad = 0;
            filter.Range = 0xFFFFFFFF;
            filter.Mode = 0;
            filter.Channel = 0;
            filter.SubmodeMask = 0;
            filter.CodingInfoMask = 0;
            filter.FileId = 0;
            filter.SubmodeValue = 0;
            filter.CodingInfoValue = 0;
            filter.TrueConnection = (byte)i;
            filter.FalseConnection = 0xFF;
        }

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
            Array.Clear(Area.Blocks[i].Data);
        }

        Area.FreeBlockCount = MaxBlocks;
        Area.OneSectorStored = false;
    }

    private void ResetDirectoryAndSearch()
    {
        _fileInfoValid = false;
        Area.RootDirectoryRecord = default;
        Area.CurrentDirectorySector = 0;
        Area.CurrentDirectorySize = 0;
        Area.CurrentDirectoryFileIdOffset = 0;
        Array.Clear(Area.Files);
        Area.FileCount = 0;
        Area.FileInfoMore = false;
        Area.LastBuffer = 0xFF;
        Area.CalculatedSize = 0;
        Area.FadSearchSector = 0;
        Area.FadSearchPartition = 0;
        Area.FadSearchAddress = 0;
    }

    public void ResetAfterSystemCommand()
    {
        _connections.ClearCdda();
        _playbackPositionFad = null;
        _systemResetMicroseconds = (uint)((4_880_000UL * 1_000_000 + CdClockHz - 1) / CdClockHz);
        Area.Reg.Cr1 = Area.Reg.Cr2 = Area.Reg.Cr3 = Area.Reg.Cr4 = 0;
        Area.Reg.Hirq = Area.Reg.HirqMask = 0;
        UpdateInterruptLine();
        Area.BufferFull = Area.DiskChanged = 0;
        Area.Status = StatusBusy;
    }

}
