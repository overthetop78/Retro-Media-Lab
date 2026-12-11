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

    private static void FadToMsf(int fad, Span<byte> msf)
    {
        msf[0] = unchecked((byte)(fad / (75 * 60)));
        fad -= msf[0] * (75 * 60);
        msf[1] = unchecked((byte)(fad / 75));
        fad -= msf[1] * 75;
        msf[2] = unchecked((byte)fad);
    }

    private static byte NumberToBcd(byte number) => (byte)(((number / 10) << 4) | (number % 10));

    private static void FadToMsfBcd(int fad, Span<byte> msf)
    {
        FadToMsf(fad, msf);
        msf[0] = NumberToBcd(msf[0]);
        msf[1] = NumberToBcd(msf[1]);
        msf[2] = NumberToBcd(msf[2]);
    }

    private static byte BcdToNumber(byte bcd) => (byte)((bcd >> 4) * 10 + (bcd & 0xF));

    internal static uint MsfBcdToFad(byte minutes, byte seconds, byte frames)
    {
        uint fad = 0;
        fad += BcdToNumber(minutes);
        fad *= 60;
        fad += BcdToNumber(seconds);
        fad *= 75;
        fad += BcdToNumber(frames);
        return fad;
    }

    private void DoToc()
    {
        _communication = CommunicationState.NoTransfer;
        if (_drive.TocEntry >= _drive.NumTocEntries)
        {
            _drive.State.CurrentOperation = (byte)StatusOperation.Idle;
            MakeStatusData(_drive.State, _drive.StateData);
            return;
        }

        _drive.State.CurrentOperation = (byte)StatusOperation.ReadToc;
        _drive.StateData[0] = _drive.State.CurrentOperation;

        SaturnCdInterface.Toc10Entry entry = _drive.Toc[_drive.TocEntry++];
        _drive.StateData[1] = entry.ControlAddress;
        _drive.StateData[2] = entry.TrackNumber;
        _drive.StateData[3] = entry.Point;
        _drive.StateData[4] = entry.Minute;
        _drive.StateData[5] = entry.Second;
        _drive.StateData[6] = entry.Frame;
        _drive.StateData[7] = entry.Zero;
        _drive.StateData[8] = entry.PointMinute;
        _drive.StateData[9] = entry.PointSecond;
        _drive.StateData[10] = entry.PointFrame;
        SetChecksum(_drive.StateData);

    }

    private uint GetTrackStartFad(int trackNumber)
    {
        int index = trackNumber == -1 ? _drive.NumTracks : trackNumber - 1;
        SaturnCdInterface.Toc10Entry track = _drive.Tracks[index];
        return MsfBcdToFad(track.PointMinute, track.PointSecond, track.PointFrame);
    }

    private int GetTrackFad(int trackNumber, int fad, ref int index)
    {
        int trackFad = unchecked(fad - (int)GetTrackStartFad(trackNumber));
        if (trackFad < 0)
            index = 1;
        return trackFad;
    }

    private int Toc10GetTrack(int fad)
    {
        int count = _drive.NumTracks;
        if (count <= 0)
            return 1;

        if (fad < GetTrackStartFad(1))
            return 1;

        for (int i = 0; i < count; i++)
        {
            uint trackStart = GetTrackStartFad(i + 1);
            uint trackEnd = i + 1 == count ? GetTrackStartFad(-1) : GetTrackStartFad(i + 2);
            if (fad >= trackStart && fad < trackEnd)
                return i + 1;
        }

        return 0;
    }
}
