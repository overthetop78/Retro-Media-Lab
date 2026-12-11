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

    public void Execute(uint timing)
    {
        if (_systemResetMicroseconds != 0)
        {
            if (timing < _systemResetMicroseconds)
            {
                _systemResetMicroseconds -= timing;
                return;
            }

            timing -= _systemResetMicroseconds;
            ushort interruptMask = Area.Reg.HirqMask;
            Reset();
            Area.Reg.HirqMask = interruptMask;
            Area.Reg.Hirq = 0;
            Area.CdDeviceOutput = null;
            Area.CdDeviceOutputNumber = 0xFF;
            if (GetMediaDriveStatus() is 0 or 1)
            {
                _driveStartupMicroseconds = 1_000_000 + (1_000u * 1_000_000 + CdClockHz - 1) / CdClockHz;
                Area.Status = StatusBusy;
            }
            SetHirq(HirqCmok | HirqDchg | HirqEsel | HirqEhst | HirqMped | HirqEcpy | HirqEfls);
        }

        uint seekTiming = AdvanceEjection(timing);
        if (_driveStartupMicroseconds != 0)
        {
            if (seekTiming < _driveStartupMicroseconds)
            {
                _driveStartupMicroseconds -= seekTiming;
                seekTiming = 0;
            }
            else
            {
                seekTiming -= _driveStartupMicroseconds;
                _driveStartupMicroseconds = 0;
                RefreshMediaToc();
                if (_initialSeekPhase == InitialSeekPhase.None
                    && (Area.Status & 0x0F) == StatusBusy)
                {
                    _seekToPlayback = false;
                    _seekOriginFad = 0;
                    _seekPauseFad = 150;
                    _initialSeekPhase = InitialSeekPhase.Position;
                    _initialSeekMicroseconds = CdClocksToMicroseconds(500);
                }
            }
        }
        if (_initialSeekPhase != InitialSeekPhase.None)
            AdvanceInitialSeek(seekTiming);

        Area.StatusCycles = unchecked(Area.StatusCycles + timing * 3);
        Area.PeriodicCycles = unchecked(Area.PeriodicCycles + timing * 3);

        uint commandTime = timing;
        while (commandTime > 0)
        {
            if (Area.CommandExecutionTiming != 0)
            {
                if (commandTime < Area.CommandExecutionTiming)
                {
                    Area.CommandExecutionTiming -= commandTime;
                    break;
                }

                commandTime -= Area.CommandExecutionTiming;
                Area.CommandExecutionTiming = 0;
                CompleteDelayedCommand();
                continue;
            }

            if (Area.CommandTiming == 0)
                break;
            if (commandTime < Area.CommandTiming)
            {
                Area.CommandTiming -= commandTime;
                break;
            }

            commandTime -= Area.CommandTiming;
            ExecuteCommand();
            Area.CommandTiming = 0;
        }

        if (Area.StatusCycles >= Area.StatusTiming && _ejectPhase == EjectPhase.None)
        {
            Area.StatusCycles -= Area.StatusTiming;
            switch (GetMediaDriveStatus())
            {
                case 0:
                case 1:
                    if ((Area.Status & 0xF) == StatusNoDisc || (Area.Status & 0xF) == StatusOpen)
                    {
                        Area.Status = StatusPause;
                        Area.DiskChanged = 1;
                    }
                    break;
                case 2:
                    if ((Area.Status & 0xF) != StatusNoDisc)
                    {
                        Area.Status = StatusNoDisc;
                        _playbackPositionFad = null;
                        Area.RootDirectoryRecord = default;
                        Area.CurrentDirectorySector = 0;
                        _fileInfoValid = false;
                    }
                    break;
                case 3:
                    if ((Area.Status & 0xF) != StatusOpen)
                    {
                        Area.Status = StatusOpen;
                        _playbackPositionFad = null;
                        Area.RootDirectoryRecord = default;
                        Area.CurrentDirectorySector = 0;
                        _fileInfoValid = false;
                    }
                    break;
            }
        }

        if (Area.PeriodicCycles >= Area.PeriodicTiming)
        {
            Area.PeriodicCycles -= Area.PeriodicTiming;

            switch (Area.Status & 0xF)
            {
                case StatusPause:
                    break;
                case StatusPlay:
                {
                    int result = ReadFilteredSector(Area.Fad, out Partition? partition);
                    switch (result)
                    {
                        case 0:
                            Area.Fad++;
                            Area.CdInterface!.ReadAheadFad(Area.Fad);

                            if (partition is not null)
                            {
                                Area.OneSectorStored = true;
                                SetHirq(HirqCsct);
                            }

                            if (Area.Fad >= Area.PlayEndFad)
                            {
                                if (Area.RepeatCount >= Area.MaxRepeat)
                                {
                                    Area.Status = StatusPause;
                                    SetTiming(0);
                                    SetHirq(HirqPend);
                                    if (Area.PlayType == PlayTypeFile)
                                        SetHirq(HirqEfls);
                                }
                                else
                                {
                                    Area.Fad = Area.PlayFad;
                                    if (Area.RepeatCount < 0xE)
                                        Area.RepeatCount++;
                                    Area.Track = FadToTrack(Area.Fad);
                                }
                            }
                            break;
                        case -1:
                        case -2:
                            break;
                    }
                    break;
                }
                case StatusScan:
                    AdvanceScan();
                    break;
                case StatusSeek:
                    break;
                case StatusRetry:
                    break;
            }

            WriteSubcodeQReport(Area.TransferSubcodeQ);
            if (Area.Command != 0)
            {
                SetHirq(HirqScdq);
                return;
            }

            if (_authenticatingDisc)
            {
                Area.Reg.Cr1 = (StatusPeriodic << 8) | 0xFF;
                Area.Reg.Cr2 = Area.Reg.Cr3 = Area.Reg.Cr4 = 0xFFFF;
            }
            else
            {
                Area.Status |= StatusPeriodic;
                ReportCdStatus(Area.Status);
            }
            SetHirq(HirqScdq);
        }

        if (Area.CartridgeType == NetlinkCartridge)
            _connections.ExecuteNetlink(timing);
        else if (Area.CartridgeType == JapaneseModemCartridge)
            _connections.ExecuteJapaneseModem(timing);
    }

    public int GetTimeToNextSector()
    {
        if ((Area.Status & 0xF) != StatusPlay)
            return 0;

        int time = (int)(unchecked(Area.PeriodicTiming - Area.PeriodicCycles + 2) / 3);
        return time < 0 ? 0 : time;
    }

    private static uint CdClocksToMicroseconds(uint clocks) =>
        (uint)(((ulong)clocks * 1_000_000 + CdClockHz - 1) / CdClockHz);

    private void AdvanceInitialSeek(uint timing)
    {
        const uint firstFad = 150;
        const uint dataSectorClocks = CdClockHz / 150;
        Span<byte> q = stackalloc byte[12];
        byte expectedStatus = _initialSeekPhase == InitialSeekPhase.FirstSector ? StatusSeek : StatusBusy;
        if ((Area.Status & 0x0F) != expectedStatus)
        {
            if (_authenticatingDisc)
                FinishDiscAuthentication(0);
            _initialSeekPhase = InitialSeekPhase.None;
            _initialSeekMicroseconds = 0;
            return;
        }

        while (_initialSeekPhase != InitialSeekPhase.None && timing >= _initialSeekMicroseconds)
        {
            timing -= _initialSeekMicroseconds;
            switch (_initialSeekPhase)
            {
                case InitialSeekPhase.Position:
                    _initialSeekFad = _seekToPlayback
                        ? Math.Min(Math.Max(Area.PlayFad, firstFad), TrackToFad(0xFFFF))
                        : _seekPauseFad;
                    byte track = FadToTrack(_initialSeekFad);
                    byte repeatCount = Area.RepeatCount;
                    byte firstTrack = (byte)(Area.Toc[99] >> 16);
                    SetupDefaultPlayStats(track is 0 or 0xFF
                        ? firstTrack is >= 1 and <= 99 ? firstTrack : (byte)1
                        : track, false);
                    if (_seekToPlayback)
                    {
                        Area.Options = 8;
                        Area.RepeatCount = repeatCount;
                    }
                    if (_initialSeekFad == TrackToFad(0xFFFF))
                    {
                        Area.Track = 0xAA;
                        Area.ControlAddress = (byte)(Area.Toc[101] >> 24);
                    }
                    Area.Fad = _initialSeekFad;
                    _playbackPositionFad = null;
                    Area.CdInterface!.ReadAheadFad(_initialSeekFad);
                    _initialSeekPhase = InitialSeekPhase.Seek;
                    _initialSeekMicroseconds = CdClocksToMicroseconds(256_000u - 500);
                    break;
                case InitialSeekPhase.Seek:
                    Area.Status = StatusSeek;
                    _initialSeekPhase = InitialSeekPhase.FirstSector;
                    int fadDelta = (int)_initialSeekFad - (int)_seekOriginFad;
                    uint seekClocks = 12 * dataSectorClocks;
                    seekClocks += (uint)Math.Abs(fadDelta) * (fadDelta < 0 ? 28u : 26u);
                    if (fadDelta < 0 || fadDelta >= 150)
                        seekClocks += dataSectorClocks;
                    uint sectorClocks = (Area.ControlAddress & 0x40) != 0 ? dataSectorClocks : CdClockHz / 75;
                    _initialSeekMicroseconds = CdClocksToMicroseconds(seekClocks + sectorClocks);
                    break;
                case InitialSeekPhase.FirstSector:
                    if (TryReadSubchannelQ(_initialSeekFad, q))
                    {
                        if (_authenticatingDisc)
                        {
                            FinishDiscAuthentication(ReadDiscAuthentication(_initialSeekFad));
                            _seekOriginFad = _initialSeekFad;
                            Area.Status = StatusBusy;
                            _initialSeekPhase = InitialSeekPhase.Position;
                            _initialSeekMicroseconds = CdClocksToMicroseconds(500);
                            break;
                        }

                        if (_seekToPlayback)
                        {
                            Area.Fad = _initialSeekFad;
                            Area.IsAudio = (q[0] & 0x40) == 0 ? 1 : 0;
                            Area.Status = StatusPlay;
                            Area.PeriodicCycles = 0;
                            SetTiming(1);
                        }
                        else
                        {
                            Area.Fad = _initialSeekFad;
                            Area.Status = StatusPause;
                            SetTiming(0);
                        }
                    }
                    else if (++_initialSeekFad < (Area.Toc[101] & 0xFFFFFF))
                    {
                        _initialSeekMicroseconds = CdClocksToMicroseconds(dataSectorClocks);
                        break;
                    }
                    else
                    {
                        if (_authenticatingDisc)
                            FinishDiscAuthentication(0);
                        Area.Status = StatusError;
                    }
                    _initialSeekPhase = InitialSeekPhase.None;
                    _initialSeekMicroseconds = 0;
                    break;
            }
        }

        if (_initialSeekPhase != InitialSeekPhase.None)
            _initialSeekMicroseconds -= timing;
    }

    public void SetAudioPlaying(bool playing) => Area.IsAudio = playing ? 1 : 0;

    public void SetTiming(int playing)
    {
        if (playing != 0)
        {
            if (Area.IsAudio != 0 || Area.Speed1X == 1)
                Area.PeriodicTiming = 40000;
            else
                Area.PeriodicTiming = 20000;
        }
        else
        {
            Area.PeriodicTiming = 50000;
        }
    }

    private void SetCommandTiming(byte command)
    {
        Area.CommandTiming = command == 0x02 ? 250u : 50u;
    }

}
