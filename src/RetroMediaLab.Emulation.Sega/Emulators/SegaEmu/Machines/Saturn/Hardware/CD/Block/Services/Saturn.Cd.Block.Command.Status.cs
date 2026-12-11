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

    private void ReportCdStatus(byte status)
    {
        uint fad = ReportedFad;
        Area.Reg.Cr1 = (ushort)((status << 8) | ((Area.Options & 0xF) << 4) | (Area.RepeatCount & 0xF));
        Area.Reg.Cr2 = (ushort)((Area.ControlAddress << 8) | Area.Track);
        Area.Reg.Cr3 = (ushort)(((uint)Area.Index << 8) | ((fad >> 16) & 0xFF));
        Area.Reg.Cr4 = unchecked((ushort)fad);
    }

    private void ReportMpegStatus(byte status)
    {
        Area.Reg.Cr1 = (ushort)((status << 8) | Area.ActionStatus);
        Area.Reg.Cr2 = Area.VideoCounter;
        Area.Reg.Cr3 = (ushort)((Area.PictureInfo << 8) | Area.MpegAudioStatus);
        Area.Reg.Cr4 = Area.MpegVideoStatus;
    }

    private void GetStatus()
    {
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
    }

    private void GetHardwareInfo()
    {
        if ((Area.Status & 0xF) != StatusOpen && (Area.Status & 0xF) != StatusNoDisc)
            Area.DiskChanged = 0;

        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0x0201;

        if (Area.MpegAuthentication != 0)
            Area.Reg.Cr3 = 1;
        else
            Area.Reg.Cr3 = 0;

        Area.Reg.Cr4 = 0x0400;
        SetHirq(HirqCmok);
    }

    private void GetToc()
    {
        Area.CdInterface!.ReadToc(Area.Toc);
        Area.TransferCount = 0;
        Area.InfoTransferType = 0;
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0xCC;
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok | HirqDrdy);
        Area.Status = StatusPause;
    }

    private void GetSessionInfo()
    {
        switch (_executingCommandData[0] & 0xFF)
        {
            case 0:
                Area.Reg.Cr3 = (ushort)(0x0100 | ((Area.Toc[101] & 0xFF0000) >> 16));
                Area.Reg.Cr4 = unchecked((ushort)Area.Toc[101]);
                break;
            case 1:
                Area.Reg.Cr3 = 0x0100;
                Area.Reg.Cr4 = 0;
                break;
            default:
                Area.Reg.Cr3 = 0xFFFF;
                Area.Reg.Cr4 = 0xFFFF;
                break;
        }

        Area.Status = StatusPause;
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0;
        SetHirq(HirqCmok);
    }

    private void InitializeCdSystem()
    {
        _connections.ClearCdda();
        byte flags = unchecked((byte)_executingCommandData[0]);

        if ((Area.Status & 0xF) != StatusOpen && (Area.Status & 0xF) != StatusNoDisc)
        {
            Area.Status = StatusPause;
            Area.Fad = 150;
            _playbackPositionFad = null;
        }

        if ((flags & 0x10) != 0)
            Area.Speed1X = 1;
        else
            Area.Speed1X = 0;

        ushort value = (ushort)(Area.Reg.Hirq & 0xFFE5);
        Area.BufferFull = 0;
        if (Area.DiskChanged != 0)
            value |= HirqDchg;
        else
            value &= unchecked((ushort)~HirqDchg);

        ReportCdStatus(Area.Status);
        Area.Reg.Hirq = (ushort)(value | HirqCmok | HirqEsel);
        UpdateInterruptLine();
    }

    private void OpenTray()
    {
        _playbackPositionFad = null;
        Area.Status = StatusOpen;
        Area.RootDirectoryRecord = default;
        Area.CurrentDirectorySector = 0;
        _fileInfoValid = false;
        ReportCdStatus(Area.Status);
        Area.Reg.Hirq = HirqCmok | HirqDchg;
        UpdateInterruptLine();
    }

    private void EndDataTransfer()
    {
        if (Area.CdWordNumber != 0)
        {
            Area.Reg.Cr1 = (ushort)(((uint)Area.Status << 8) | ((Area.CdWordNumber >> 17) & 0xFF));
            Area.Reg.Cr2 = unchecked((ushort)(Area.CdWordNumber >> 1));
            Area.Reg.Cr3 = 0;
            Area.Reg.Cr4 = 0;
        }
        else
        {
            Area.Reg.Cr1 = (ushort)((Area.Status << 8) | 0xFF);
            Area.Reg.Cr2 = 0xFFFF;
            Area.Reg.Cr3 = 0;
            Area.Reg.Cr4 = 0;
        }

        switch (Area.DataTransferType)
        {
            case TransferGetSector:
                SetHirq(HirqEhst);
                break;
            case TransferGetDeleteSector:
                if (Area.Partitions[Area.DataTransferPartitionNumber].Size <= 0)
                    break;

                Area.DataTransferType = TransferInvalid;
                DeleteTransferredSectors();
                if (Area.FreeBlockCount == MaxBlocks)
                    Area.OneSectorStored = false;
                SetHirq(HirqEhst);
                break;
        }

        Area.CdWordNumber = 0;
        SetHirq(HirqCmok);
    }

}
