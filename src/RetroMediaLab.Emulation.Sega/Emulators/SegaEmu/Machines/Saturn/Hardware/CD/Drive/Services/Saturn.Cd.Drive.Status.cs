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

    private void UpdateStatusInfo()
    {
        int index = 0;
        int trackNumber = 0;
        int trackFad;
        if (_drive.DiscFad >= GetTrackStartFad(-1))
            trackFad = unchecked((int)_drive.DiscFad);
        else
        {
            trackNumber = Toc10GetTrack((int)_drive.DiscFad);
            GetTrackFad(trackNumber, (int)(_drive.DiscFad + 4), ref index);
            trackFad = unchecked((int)(_drive.DiscFad - GetTrackStartFad(trackNumber)));
        }

        if (trackFad < 0)
            trackFad = -trackFad;
        else
            index = 1;

        StateSetMsfInfo(ref _drive.State, trackFad, unchecked((int)_drive.DiscFad));

        if (_drive.DiscFad >= GetTrackStartFad(-1))
        {
            _drive.State.QSubcode = 1;
            _drive.State.IndexField = 1;
            _drive.State.TrackNumber = 0xAA;
        }
        else
        {
            _drive.State.QSubcode = _drive.Tracks[trackNumber - 1].ControlAddress;
            _drive.State.IndexField = (byte)index;
            _drive.State.TrackNumber = NumberToBcd((byte)trackNumber);
        }
    }

    private void MakeRingStatus()
    {
        uint fad = _drive.DiscFad + 4;
        Span<byte> msf = stackalloc byte[3];
        FadToMsfBcd(unchecked((int)_drive.DiscFad), msf);

        _drive.StateData[0] = (byte)StatusOperation.SeekSecurityRing2;
        _drive.StateData[1] = 0x44;
        _drive.StateData[2] = 0xF1;
        _drive.StateData[3] = (byte)(fad >> 16);
        _drive.StateData[4] = (byte)(fad >> 8);
        _drive.StateData[5] = (byte)fad;
        _drive.StateData[6] = 0x09;
        _drive.StateData[7] = 0x09;
        _drive.StateData[8] = 0x09;
        _drive.StateData[9] = 0x09;
        _drive.StateData[10] = msf[2];
        SetChecksum(_drive.StateData);
    }

    private StatusOperation GetMediaOperation() => cdBlock.GetMediaDriveStatus() switch
    {
        3 => StatusOperation.LidOpen,
        2 => StatusOperation.NoDisc,
        _ => StatusOperation.Idle,
    };

    private static void StateSetMsfInfo(ref SaturnCdDriveState.Status state, int trackFad, int absoluteFad)
    {
        Span<byte> msf = stackalloc byte[3];
        FadToMsfBcd(trackFad, msf);
        state.Minutes = msf[0];
        state.Seconds = msf[1];
        state.Frame = msf[2];
        FadToMsfBcd(absoluteFad, msf);
        state.AbsoluteMinutes = msf[0];
        state.AbsoluteSeconds = msf[1];
        state.AbsoluteFrame = msf[2];
    }

    private static void MakeStatusData(in SaturnCdDriveState.Status state, Span<byte> data)
    {
        data[0] = state.CurrentOperation;
        data[1] = state.QSubcode;
        data[2] = state.TrackNumber;
        data[3] = state.IndexField;
        data[4] = state.Minutes;
        data[5] = state.Seconds;
        data[6] = state.Frame;
        data[7] = 4;
        data[8] = state.AbsoluteMinutes;
        data[9] = state.AbsoluteSeconds;
        data[10] = state.AbsoluteFrame;
        SetChecksum(data);
    }
}
