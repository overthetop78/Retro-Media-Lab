using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    internal uint GetBaseFad(MountedDisc disc, GdRomDiscType type)
    {
        if (type == GdRomDiscType.GdRom)
            return HighDensityFirstFad;
        int lastSession = disc.Tracks.Max(track => track.Session);
        return disc.Tracks.First(track => track.Session == lastSession).StartFad;
    }

    public void GetToc(uint* toc, int area)
    {
        Span<uint> entries = new(toc, TocEntryCount);
        entries.Fill(uint.MaxValue);
        MountedDisc? disc = CurrentDisc;
        if (disc is null || _drive.IsTrayOpening || area is not (0 or 1))
            return;
        bool isGdRom = disc.DiscType == GdRomDiscType.GdRom;
        if (!isGdRom && area == 1)
            return;
        GdRomMediaTrack? first = null;
        GdRomMediaTrack? last = null;
        foreach (GdRomMediaTrack track in disc.Tracks)
        {
            if (isGdRom && (area == 0 ? track.Number >= 3 : track.Number < 3))
            {
                continue;
            }

            if (track.Number is < MinimumTrackNumber or > MaximumTracks)
                continue;
            first ??= track;
            last = track;
            entries[track.Number - 1] = TrackInfo(track.Control, track.StartFad);
        }

        if (first is not { } initial || last is not { } final)
        {
            return;
        }

        entries[TocFirstTrackIndex] = TrackInfo(initial.Control, (uint)initial.Number << 16);
        entries[TocLastTrackIndex] = TrackInfo(final.Control, (uint)final.Number << 16);
        uint leadOut = isGdRom && area == 0 ? final.EndFadExclusive : disc.LeadOutFad;
        entries[TocLeadOutIndex] = TrackInfo(4, leadOut);
    }

    private uint TrackInfo(byte control, uint fad) => (uint)((control << 4) | 1) | ((fad >> 8) & 0xff00u) | ((fad << 8) & 0xff0000u) | (fad << 24);
    internal void GetSessionInfo(byte* info, uint session)
    {
        MountedDisc? disc = CurrentDisc;
        if (disc is null)
            return;
        info[0] = 2;
        info[1] = 0;
        byte track = 0;
        uint fad = 0;
        if (session == 0)
        {
            track = checked((byte)disc.SessionCount);
            fad = disc.LeadOutFad;
        }
        else
        {
            foreach (GdRomMediaTrack entry in disc.Tracks)
            {
                if (entry.Session != session)
                    continue;
                track = checked((byte)entry.Number);
                fad = entry.StartFad;
                break;
            }
        }

        info[2] = track;
        info[3] = (byte)(fad >> 16);
        info[4] = (byte)(fad >> 8);
        info[5] = (byte)fad;
    }

    internal bool ContainsSectorRange(uint fad, uint count)
    {
        MountedDisc? disc = CurrentDisc;
        if (disc is null)
            return false;
        if (count == 0)
            return true;
        ulong endExclusive = (ulong)fad + count;
        foreach (GdRomMediaTrack track in disc.Tracks)
        {
            if (track.StartFad > fad)
                return false;
            if (track.EndFadExclusive <= fad)
                continue;
            fad = track.EndFadExclusive;
            if (fad >= endExclusive)
                return true;
        }

        return false;
    }

    public uint GetTrackNumber(uint fad, out uint elapsed)
    {
        MountedDisc? disc = Volatile.Read(ref _disc);
        if (disc is not null)
        {
            foreach (GdRomMediaTrack track in disc.Tracks)
            {
                if (fad >= track.StartFad && fad < track.EndFadExclusive)
                {
                    elapsed = fad - track.StartFad;
                    return (uint)track.Number;
                }
            }
        }

        elapsed = 0;
        return LeadOutTrackNumber;
    }

    public bool GetTrack(uint trackNumber, ref uint startFad, ref uint endFad)
    {
        MountedDisc? disc = CurrentDisc;
        if (trackNumber == 0 || disc is null || trackNumber > disc.Tracks.Length)
            return false;
        GdRomMediaTrack track = disc.Tracks[(int)trackNumber - 1];
        startFad = track.StartFad;
        endFad = track.EndFadExclusive != 0 ? track.EndFadExclusive - 1 : (trackNumber == disc.Tracks.Length ? HighDensityEndFad : disc.Tracks[(int)trackNumber].StartFad) - 1;
        return true;
    }

    public void GetTrackAdrAndControl(uint trackNumber, out byte adr, out byte control)
    {
        MountedDisc? disc = Volatile.Read(ref _disc);
        if (disc is null || trackNumber == 0 || trackNumber > disc.Tracks.Length)
        {
            adr = control = 0;
            return;
        }

        GdRomMediaTrack track = disc.Tracks[(int)trackNumber - 1];
        adr = 1;
        control = track.Control;
    }
}
