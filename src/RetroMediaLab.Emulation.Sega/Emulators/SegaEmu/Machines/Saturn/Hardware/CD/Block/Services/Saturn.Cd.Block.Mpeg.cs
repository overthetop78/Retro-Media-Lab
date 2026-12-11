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

    private void MpegGetStatus()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegGetInterrupt()
    {
        uint interrupt = 0;
        interrupt &= Area.MpegInterruptMask;
        Area.Reg.Cr1 = (ushort)(((uint)Area.Status << 8) | ((interrupt >> 16) & 0xFF));
        Area.Reg.Cr2 = unchecked((ushort)interrupt);
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetInterruptMask()
    {
        Area.MpegInterruptMask = ((uint)(_executingCommandData[0] & 0xFF) << 16) | _executingCommandData[1];
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegInitialize()
    {
        if (Area.MpegAuthentication != 0)
            Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        else
            Area.Reg.Cr1 = 0xFF00;

        if (_executingCommandData[1] == 1)
            SetHirq(HirqCmok | HirqMpcm | HirqMped | HirqMpst);
        else
            SetHirq(HirqCmok | HirqMped | HirqMpst);

        Area.Reg.Cr2 = 0;
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
    }

    private void MpegSetMode()
    {
        byte videoPlayMode = unchecked((byte)_executingCommandData[0]);
        byte decodeTimingMode = (byte)(_executingCommandData[1] >> 8);
        byte outputMode = unchecked((byte)_executingCommandData[1]);
        byte streamLayerMode = (byte)(_executingCommandData[2] >> 8);

        if (videoPlayMode != 0xFF)
            Area.Mode.VideoPlayMode = videoPlayMode;
        if (decodeTimingMode != 0xFF)
            Area.Mode.DecodeTimingMode = decodeTimingMode;
        if (outputMode != 0xFF)
            Area.Mode.OutputMode = outputMode;
        if (streamLayerMode != 0xFF)
            Area.Mode.StreamLayerMode = streamLayerMode;

        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegPlay()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetDecodingMethod()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetConnection()
    {
        int next = _executingCommandData[2] >> 8;
        if (next == 0)
        {
            Area.MpegConnections[0].AudioConnection = unchecked((byte)_executingCommandData[0]);
            Area.MpegConnections[0].AudioLayer = (byte)(_executingCommandData[1] >> 8);
            Area.MpegConnections[0].AudioBuffer = unchecked((byte)_executingCommandData[1]);
            Area.MpegConnections[0].VideoConnection = unchecked((byte)_executingCommandData[2]);
            Area.MpegConnections[0].VideoLayer = (byte)(_executingCommandData[3] >> 8);
            Area.MpegConnections[0].VideoBuffer = unchecked((byte)_executingCommandData[3]);
        }
        else
        {
            Area.MpegConnections[1].AudioConnection = unchecked((byte)_executingCommandData[0]);
            Area.MpegConnections[1].AudioLayer = (byte)(_executingCommandData[1] >> 8);
            Area.MpegConnections[1].AudioBuffer = unchecked((byte)_executingCommandData[1]);
            Area.MpegConnections[1].VideoConnection = unchecked((byte)_executingCommandData[2]);
            Area.MpegConnections[1].VideoLayer = (byte)(_executingCommandData[3] >> 8);
            Area.MpegConnections[1].VideoBuffer = unchecked((byte)_executingCommandData[3]);
        }

        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegGetConnection()
    {
        int next = _executingCommandData[2] >> 8;
        if (next == 0)
        {
            Area.Reg.Cr1 = (ushort)((Area.Status << 8) | Area.MpegConnections[0].AudioConnection);
            Area.Reg.Cr2 = (ushort)((Area.MpegConnections[0].AudioLayer << 8) | Area.MpegConnections[0].AudioBuffer);
            Area.Reg.Cr3 = Area.MpegConnections[0].VideoConnection;
            Area.Reg.Cr4 = (ushort)((Area.MpegConnections[0].VideoLayer << 8) | Area.MpegConnections[0].VideoBuffer);
        }
        else
        {
            Area.Reg.Cr1 = (ushort)((Area.Status << 8) | Area.MpegConnections[1].AudioConnection);
            Area.Reg.Cr2 = (ushort)((Area.MpegConnections[1].AudioLayer << 8) | Area.MpegConnections[1].AudioBuffer);
            Area.Reg.Cr3 = Area.MpegConnections[1].VideoConnection;
            Area.Reg.Cr4 = (ushort)((Area.MpegConnections[1].VideoLayer << 8) | Area.MpegConnections[1].VideoBuffer);
        }

        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetStream()
    {
        int next = _executingCommandData[2] >> 8;
        if (next == 0)
        {
            Area.MpegStreams[0].AudioStream = unchecked((byte)_executingCommandData[0]);
            Area.MpegStreams[0].AudioStreamId = (byte)(_executingCommandData[1] >> 8);
            Area.MpegStreams[0].AudioChannel = unchecked((byte)_executingCommandData[1]);
            Area.MpegStreams[0].VideoStream = unchecked((byte)_executingCommandData[2]);
            Area.MpegStreams[0].VideoStreamId = (byte)(_executingCommandData[3] >> 8);
            Area.MpegStreams[0].VideoChannel = unchecked((byte)_executingCommandData[3]);
        }
        else
        {
            Area.MpegStreams[1].AudioStream = unchecked((byte)_executingCommandData[0]);
            Area.MpegStreams[1].AudioStreamId = (byte)(_executingCommandData[1] >> 8);
            Area.MpegStreams[1].AudioChannel = unchecked((byte)_executingCommandData[1]);
            Area.MpegStreams[1].VideoStream = unchecked((byte)_executingCommandData[2]);
            Area.MpegStreams[1].VideoStreamId = (byte)(_executingCommandData[3] >> 8);
            Area.MpegStreams[1].VideoChannel = unchecked((byte)_executingCommandData[3]);
        }

        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegGetStream()
    {
        int next = _executingCommandData[2] >> 8;
        if (next == 0)
        {
            Area.Reg.Cr1 = (ushort)((Area.Status << 8) | Area.MpegStreams[0].AudioStream);
            Area.Reg.Cr2 = (ushort)((Area.MpegStreams[0].AudioStreamId << 8) | Area.MpegStreams[0].AudioChannel);
            Area.Reg.Cr3 = Area.MpegStreams[0].VideoStream;
            Area.Reg.Cr4 = (ushort)((Area.MpegStreams[0].VideoStreamId << 8) | Area.MpegStreams[0].VideoChannel);
        }
        else
        {
            Area.Reg.Cr1 = (ushort)((Area.Status << 8) | Area.MpegStreams[1].AudioStream);
            Area.Reg.Cr2 = (ushort)((Area.MpegStreams[1].AudioStreamId << 8) | Area.MpegStreams[1].AudioChannel);
            Area.Reg.Cr3 = Area.MpegStreams[1].VideoStream;
            Area.Reg.Cr4 = (ushort)((Area.MpegStreams[1].VideoStreamId << 8) | Area.MpegStreams[1].VideoChannel);
        }

        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegDisplay()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetWindow()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetBorderColor()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetFade()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetVideoEffects()
    {
        ReportMpegStatus(Area.Status);
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void MpegSetLsi()
    {
        SetHirq(HirqCmok | HirqMpcm);
    }

    private void GetMpegRom()
    {
        Area.MpegAuthentication |= 0x300;
        Area.MpegRomOutput = Area.Filters[0];
        Area.MpegRomOutputNumber = 0;

        FileStream? rom = OpenMpegRom(Area.MpegPath);
        if (rom is not null)
        {
            using (rom)
            {
                uint readOffset = ((uint)(_executingCommandData[0] & 0xFF) << 8) | _executingCommandData[1];
                ushort readSize = _executingCommandData[3];
                long fileOffset = unchecked((int)(readOffset * Area.GetSectorSize));
                if (fileOffset >= 0)
                    rom.Seek(fileOffset, SeekOrigin.Begin);

                Partition partition = GetPartition(Area.MpegRomOutput!);
                if (Area.BufferFull == 0)
                {
                    partition.Size = 0;
                    for (int i = 0; i < readSize; i++)
                    {
                        int index = partition.BlockCount;
                        Block? block = AllocateBlock(ref partition.BlockNumbers[index], (int)Area.GetSectorSize);
                        partition.Blocks[index] = block;
                        if (block is not null)
                        {
                            int sectorSize = (int)Area.GetSectorSize;
                            rom.ReadAtLeast(block.Data.AsSpan(0, sectorSize), sectorSize, throwOnEndOfStream: false);
                            partition.BlockCount++;
                            partition.Size += (int)Area.GetSectorSize;
                        }
                    }

                    Area.OneSectorStored = true;
                    SetHirq(HirqCsct);
                }
            }
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqMped);
    }

    private static FileStream? OpenMpegRom(string? path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        try
        {
            return File.OpenRead(path);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

}
