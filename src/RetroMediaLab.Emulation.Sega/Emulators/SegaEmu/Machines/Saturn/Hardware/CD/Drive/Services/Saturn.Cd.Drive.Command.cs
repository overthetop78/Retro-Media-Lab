using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;

internal sealed partial class SaturnCdDrive
{

    private int ContinueCommand()
    {
        switch ((StatusOperation)_drive.State.CurrentOperation)
        {
            case StatusOperation.Idle:
                _communication = CommunicationState.NoTransfer;
                _drive.DiscFad++;
                if (_drive.DiscFad > _drive.TargetFad + 5)
                    _drive.DiscFad = _drive.TargetFad;
                UpdateStatusInfo();
                MakeStatusData(_drive.State, _drive.StateData);
                return TimePeriodic / _drive.Speed;

            case StatusOperation.ReadingDataSectors:
            case StatusOperation.ReadingAudioData:
            {
                bool isAudio = _drive.DiscFad >= 150 &&
                    _drive.DiscFad < GetTrackStartFad(-1) &&
                    _drive.State.CurrentOperation == (byte)StatusOperation.ReadingAudioData;
                _communication = CommunicationState.NoTransfer;
                if (isAudio)
                {
                    Span<byte> buffer = stackalloc byte[2448];
                    buffer.Clear();
                    if (CdInterface.ReadSectorFad(_drive.DiscFad, buffer) != 0)
                        receiveCdda(buffer);
                    _drive.DiscFad++;
                    CdInterface.ReadAheadFad(_drive.DiscFad);
                }
                else
                    DoDataRead();

                UpdateStatusInfo();
                _drive.State.CurrentOperation = (_drive.State.QSubcode & 0x40) != 0
                    ? (byte)StatusOperation.ReadingDataSectors
                    : (byte)StatusOperation.ReadingAudioData;
                MakeStatusData(_drive.State, _drive.StateData);
                return isAudio ? TimeAudioSector : TimeReadSector / _drive.Speed;
            }

            case StatusOperation.ReadToc:
                DoToc();
                return TimeReading;

            case StatusOperation.Seeking:
            case StatusOperation.SeekSecurityRing2:
                _drive.SeekTime++;
                UpdateSeekStatus();
                if (_drive.SeekTime > 9)
                    _drive.State.CurrentOperation = _drive.PostSeekState;
                _communication = CommunicationState.NoTransfer;
                return TimeReading;

            case StatusOperation.Stopped:
            default:
                _communication = CommunicationState.NoTransfer;
                return TimePeriodic / _drive.Speed;
        }
    }

    private static uint GetFadFromCommand(ReadOnlySpan<byte> command) =>
        ((uint)command[1] << 16) | ((uint)command[2] << 8) | command[3];

    private int DoCommand()
    {
        _drive.Speed = _drive.ReceivedData[10] == 1 ? 1 : 2;

        StatusOperation mediaOperation = GetMediaOperation();
        StatusOperation previousOperation = (StatusOperation)_drive.State.CurrentOperation;
        if (mediaOperation != StatusOperation.Idle || previousOperation is StatusOperation.LidOpen or StatusOperation.NoDisc)
        {
            _drive.State = default;
            _drive.State.CurrentOperation = (byte)mediaOperation;
            _drive.TocEntry = _drive.NumTocEntries = _drive.NumTracks = 0;
            _drive.DiscFad = _drive.TargetFad = 0;
            MakeStatusData(_drive.State, _drive.StateData);
        }

        if (mediaOperation != StatusOperation.Idle)
        {
            _communication = CommunicationState.NoTransfer;
            return TimePeriodic / _drive.Speed;
        }

        switch (_drive.ReceivedData[0])
        {
            case 0x00:
                return ContinueCommand();

            case 0x02:
                _drive.State.CurrentOperation = (byte)StatusOperation.SeekSecurityRing2;
                DoSeekCommon(StatusOperation.Idle);
                MakeRingStatus();
                _communication = CommunicationState.NoTransfer;
                return TimeReading / _drive.Speed;

            case 0x03:
            {
                int maxTrack = 0;
                Span<SaturnCdInterface.Toc10Entry> toc = stackalloc SaturnCdInterface.Toc10Entry[102];
                _drive.TocEntry = 0;
                _drive.NumTocEntries = CdInterface.ReadToc10(toc);
                for (int i = 0; i < _drive.NumTocEntries; i++)
                {
                    ref SaturnCdInterface.Toc10Entry entry = ref _drive.Toc[i * 3];
                    entry.ControlAddress = toc[i].ControlAddress;
                    entry.TrackNumber = toc[i].TrackNumber;
                    entry.Point = toc[i].Point > 0x99 ? toc[i].Point : NumberToBcd(toc[i].Point);
                    entry.Minute = NumberToBcd(toc[i].Minute);
                    entry.Second = NumberToBcd(toc[i].Second);
                    entry.Frame = NumberToBcd(unchecked((byte)(i * 3)));
                    entry.Zero = 0;
                    entry.PointMinute = NumberToBcd(toc[i].PointMinute);
                    entry.PointSecond = NumberToBcd(toc[i].PointSecond);
                    entry.PointFrame = NumberToBcd(toc[i].PointFrame);
                    _drive.Toc[i * 3 + 1] = entry;
                    _drive.Toc[i * 3 + 1].Frame = NumberToBcd(unchecked((byte)(i * 3 + 1)));
                    _drive.Toc[i * 3 + 2] = entry;
                    _drive.Toc[i * 3 + 2].Frame = NumberToBcd(unchecked((byte)(i * 3 + 2)));

                    if (entry.Point <= 0x99)
                    {
                        int trackNumber = BcdToNumber(entry.Point);
                        if (trackNumber > maxTrack)
                            maxTrack = trackNumber;
                        _drive.Tracks[trackNumber - 1] = entry;
                    }
                }

                _drive.NumTocEntries *= 3;
                for (int i = 0; i < _drive.NumTocEntries; i++)
                {
                    if (_drive.Toc[i].Point == 0xA2)
                    {
                        _drive.Tracks[maxTrack] = _drive.Toc[i];
                        break;
                    }
                }
                _drive.NumTracks = maxTrack;
                DoToc();
                return TimeReading;
            }

            case 0x04:
                _drive.State.CurrentOperation = (byte)StatusOperation.Stopped;
                MakeStatusData(_drive.State, _drive.StateData);
                _communication = CommunicationState.NoTransfer;
                return TimePeriodic / _drive.Speed;

            case 0x05:
            case 0x0A:
            case 0x0B:
                _drive.State.CurrentOperation = (byte)StatusOperation.Idle;
                MakeStatusData(_drive.State, _drive.StateData);
                _communication = CommunicationState.NoTransfer;
                return TimePeriodic / _drive.Speed;

            case 0x06:
                DoSeekCommon(StatusOperation.ReadingDataSectors);
                UpdateSeekStatus();
                _communication = CommunicationState.NoTransfer;
                return TimeReadSector / _drive.Speed;

            case 0x08:
                _drive.State.CurrentOperation = (byte)StatusOperation.Idle;
                MakeStatusData(_drive.State, _drive.StateData);
                _communication = CommunicationState.NoTransfer;
                return TimePeriodic / _drive.Speed;

            case 0x09:
                DoSeek();
                return TimeReading;
        }

        Debug.Fail("Unknown Saturn CD drive command.");
        return TimePeriodic;
    }
}
