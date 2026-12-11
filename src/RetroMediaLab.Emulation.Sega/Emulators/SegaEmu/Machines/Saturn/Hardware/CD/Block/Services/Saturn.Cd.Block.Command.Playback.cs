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

    private bool UpdatePlaybackPosition(uint fad, ReadOnlySpan<byte> subchannels, Span<byte> q)
    {
        if (!_playbackPositionFad.HasValue)
            _subcodeRelativeFad = null;
        _playbackPositionFad = fad;
        if (!DecodeSubchannelQ(subchannels, q))
            return false;

        Area.Track = q[1] >= 0xA0 ? q[1] : FromBcd(q[1]);
        Area.Index = FromBcd(q[2]);
        _subcodeRelativeFad = SubcodeMsfToFad(q[3..6]);
        return true;
    }

    private void PlayDisc()
    {
        uint startPosition = ((uint)(_executingCommandData[0] & 0xFF) << 16) | _executingCommandData[1];
        uint endPosition = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];
        uint playMode = (uint)(_executingCommandData[2] >> 8);

        if (startPosition != 0xFFFFFF && playMode != 0xFF)
        {
            if ((startPosition & 0x800000) != 0)
            {
                Area.PlayFad = startPosition & 0xFFFFF;
                SetupDefaultPlayStats(FadToTrack(Area.PlayFad), writeFad: false);
                if ((playMode & 0x80) == 0)
                    Area.Fad = Area.PlayFad;
            }
            else
            {
                if (startPosition == 0)
                    startPosition = 0x0100;

                byte track = unchecked((byte)(startPosition >> 8));
                if ((playMode & 0x80) == 0)
                {
                    SetupDefaultPlayStats(track, writeFad: true);
                    Area.PlayFad = Area.Fad;
                    Area.Track = track;
                    Area.Index = unchecked((byte)startPosition);
                }
                else
                {
                    SetupDefaultPlayStats(track, writeFad: false);
                }
            }
        }

        playMode &= 0x7F;
        if (playMode != 0x7F)
            Area.MaxRepeat = playMode;

        if (endPosition != 0xFFFFFF)
        {
            if ((endPosition & 0x800000) != 0)
                Area.PlayEndFad = Area.PlayFad + (endPosition & 0xFFFFF);
            else if (endPosition != 0)
                Area.PlayEndFad = TrackToFad(unchecked((ushort)(endPosition | 0x63)));
            else
                Area.PlayEndFad = TrackToFad(0xFFFF);
        }

        _initialSeekPhase = InitialSeekPhase.None;
        _playbackPositionFad = null;
        SetTiming(1);
        Area.Status = StatusPlay;
        Area.PlayType = PlayTypeSector;
        Area.CdInterface!.ReadAheadFad(Area.Fad);
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
    }

    private void SeekDisc()
    {
        if ((_executingCommandData[0] & 0x80) != 0)
        {
            uint fad = ((uint)(_executingCommandData[0] & 0x0F) << 16) | _executingCommandData[1];
            Area.Status = StatusPause;
            for (int i = 0; i < 16; i++)
            {
                uint trackFad = Area.Toc[i] & 0x00FFFFFF;
                if (trackFad >= fad)
                {
                    SetupDefaultPlayStats((byte)i, writeFad: true);
                    Area.Fad = fad;
                    break;
                }
            }
        }
        else if ((_executingCommandData[1] >> 8) != 0)
        {
            Area.Status = StatusPause;
            SetupDefaultPlayStats((byte)(_executingCommandData[1] >> 8), writeFad: true);
            Area.Index = unchecked((byte)_executingCommandData[1]);
        }
        else
        {
            Area.Status = StatusStandby;
            Area.Options = 0xFF;
            Area.RepeatCount = 0xFF;
            Area.ControlAddress = 0xFF;
            Area.Track = 0xFF;
            Area.Index = 0xFF;
            Area.Fad = uint.MaxValue;
        }

        _connections.ClearCdda();
        _initialSeekPhase = InitialSeekPhase.None;
        _playbackPositionFad = null;
        SetTiming(0);
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
    }

    private void ScanDisc()
    {
        int direction = _executingCommandData[0] & 0xFF;
        if (direction >= 2)
        {
            ReportCdStatus(StatusReject);
        }
        else
        {
            ReportCdStatus(StatusBusy);
            if (GetMediaDriveStatus() is 0 or 1)
            {
                _connections.ClearCdda();
                if (Area.Toc[0] == uint.MaxValue)
                    RefreshMediaToc();

                _scanReverse = direction != 0;
                _scanCounter = 0;
                _scanSector = Area.Fad == uint.MaxValue ? Area.Toc[0] & 0xFFFFFF : Area.Fad;
                Area.RepeatCount = 0;
                Area.Status = StatusScan;
                SetTiming(1);
                Area.CdInterface!.ReadAheadFad(_scanSector);
            }
        }

        SetHirq(HirqCmok);
    }

    private void AdvanceScan()
    {
        uint fad = _scanSector;
        uint firstFad = Area.Toc[0] & 0xFFFFFF;
        uint startFad = Area.PlayFad == uint.MaxValue ? firstFad : Math.Max(firstFad, Area.PlayFad);
        uint endFad = Math.Min(TrackToFad(0xFFFF), Area.PlayEndFad);
        Block work = Area.WorkBlock;

        if (fad < startFad || fad >= endFad || Area.CdInterface!.ReadSectorFad(fad, work.Data) == 0)
        {
            Area.Status = StatusPause;
            Area.IsAudio = 0;
            SetTiming(0);
            return;
        }

        work.Fad = Area.Fad = fad;
        Span<byte> q = stackalloc byte[12];
        if (UpdatePlaybackPosition(fad, work.Data.AsSpan(2352, 96), q))
        {
            Area.ControlAddress = q[0];
        }
        else
        {
            _subcodeRelativeFad = null;
            byte track = FadToTrack(fad);
            if (track is >= 1 and <= 99)
            {
                Area.ControlAddress = (byte)(Area.Toc[track - 1] >> 24);
                Area.Track = track;
                Area.Index = 1;
            }
        }

        bool isAudio = (Area.ControlAddress & 0x40) == 0;
        Area.IsAudio = isAudio ? 1 : 0;
        SetTiming(1);
        if (isAudio)
        {
            Span<byte> audio = stackalloc byte[2352];
            for (int offset = 0; offset < audio.Length; offset += sizeof(short))
            {
                short sample = BinaryPrimitives.ReadInt16LittleEndian(work.Data.AsSpan(offset));
                BinaryPrimitives.WriteInt16LittleEndian(audio[offset..], (short)(sample >> 2));
            }
            _connections.ReceiveCdda(audio);
        }

        // Scan cadence and sector increments from Mednafen cdb.cpp.
        _scanCounter += isAudio ? 2 : 1;
        if (_scanCounter < 6)
        {
            _scanSector = fad + 1;
        }
        else
        {
            _scanCounter = 0;
            const ulong rounding = 1UL << 31;
            if (_scanReverse)
            {
                uint step = 104 + (uint)((2180000UL * fad + rounding) >> 32);
                _scanSector = fad - Math.Min(fad, step);
            }
            else
            {
                _scanSector = fad + 102 + (uint)((1773936UL * fad + rounding) >> 32);
            }
            if (_scanSector >= startFad && _scanSector < endFad)
                Area.CdInterface!.ReadAheadFad(_scanSector);
        }
    }

    private byte FadToTrack(uint fad)
    {
        for (int i = 0; i < 99; i++)
        {
            if (Area.Toc[i] == uint.MaxValue)
                return 0xFF;

            if (fad >= (Area.Toc[i] & 0xFFFFFF) && fad < (Area.Toc[i + 1] & 0xFFFFFF))
                return (byte)(i + 1);
        }

        return 0;
    }

    private uint TrackToFad(ushort trackAndIndex)
    {
        if (trackAndIndex == 0xFFFF)
            return Area.Toc[101] & 0x00FFFFFF;
        int track = trackAndIndex >> 8;
        if (trackAndIndex != 0 && track < Area.Toc.Length)
        {
            if ((trackAndIndex & 0xFF) == 1)
            {
                return (track == 0 ? Area.CdWordNumber : Area.Toc[track - 1]) & 0x00FFFFFF;
            }
            if ((trackAndIndex & 0xFF) == 0x63)
                return unchecked((Area.Toc[track] & 0x00FFFFFF) - 1);
        }

        return 0;
    }

    private void SetupDefaultPlayStats(byte trackNumber, bool writeFad)
    {
        if (trackNumber <= Area.Toc.Length)
        {
            Area.Options = 0;
            Area.RepeatCount = 0;
            // cdwnum is immediately before TOC in the source Cs2 structure.
            uint trackData = trackNumber == 0 ? Area.CdWordNumber : Area.Toc[trackNumber - 1];
            Area.ControlAddress = (byte)(trackData >> 24);
            Area.Index = 1;
            Area.Track = trackNumber;
            if (writeFad)
                Area.Fad = trackData & 0x00FFFFFF;
        }
    }

}
