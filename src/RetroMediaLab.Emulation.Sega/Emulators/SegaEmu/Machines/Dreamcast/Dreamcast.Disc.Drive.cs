using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using GdRomDisc = RetroMediaLab.Emulation.Interfaces.IEmulationGdRomDisc;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastDiscDrive
{
    private static GdRomDisc? _disc;
    internal static Func<bool>? PrecacheEnabled { private get; set; }

    internal static void Init() => GdRom.Media.Init();

    internal static bool InitDrive(string path)
    {
        if (path.Length == 0)
        {
            DetachDisc(false);
            GdRom.Media.BeginDiscSwap();
            return true;
        }

        try
        {
            MountDisk(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning("Dreamcast GD-ROM: {0}", exception.Message);
            return false;
        }
    }

    internal static void InsertDisk(string path)
    {
        MountDisk(path);
        GdRom.Media.BeginDiscSwap();
    }

    private static void MountDisk(string path)
    {
        GdRomDisc disc = EmulationSdk.MediaProcessing.OpenGdRomDiscAsync(path).GetAwaiter().GetResult();
        GdRomDisc? previous = _disc;
        bool mounted = false;
        try
        {
            if (PrecacheEnabled?.Invoke() == true)
                disc.PrecacheAsync().GetAwaiter().GetResult();

            GdRomMediaTrack[] tracks = disc.Tracks.Select(track => new GdRomMediaTrack(track.SessionNumber, track.TrackNumber,
                checked((uint)(track.FirstSector + GdRomDisc.FirstFrameAddress)),
                checked((uint)(track.FirstSector + track.SectorCount + GdRomDisc.FirstFrameAddress)), track.IsAudio)).ToArray();
            Func<int, Memory<byte>, CancellationToken, ValueTask> data = disc.ReadDataSectorAsync;
            Func<int, Memory<byte>, CancellationToken, ValueTask> audio = disc.ReadAudioSectorAsync;
            Func<int, Memory<byte>, CancellationToken, ValueTask> raw = disc.ReadRawSectorAsync;
            GdRom.Media.Mount(disc, tracks,
                (frame, destination) => ReadSector(data, frame, destination),
                (frame, destination) => ReadSector(audio, frame, destination),
                (frame, destination) => ReadSector(raw, frame, destination),
                disc.Tracks.Any(track => track.HasSubchannels) ? frame => ReadSubchannel(disc, frame) : null,
                ResolveDiscType(disc));
            _disc = disc;
            mounted = true;
        }
        finally
        {
            if (mounted)
                previous?.Dispose();
            else
            {
                GdRom.Media.Unmount(disc);
                disc.Dispose();
            }
        }
    }

    private static GdRomDiscType ResolveDiscType(GdRomDisc disc)
    {
        if (disc.IsGdRom)
            return GdRomDiscType.GdRom;

        if (disc.IsXa)
            return GdRomDiscType.CdRom_XA;

        if (disc.Tracks.All(track => track.IsAudio))
            return GdRomDiscType.CdDA;

        return GdRomDiscType.CdRom;
    }

    internal static void OpenLid() => DetachDisc(true);

    internal static void Term()
    {
        try
        {
            DetachDisc(false);
        }
        finally
        {
            GdRom.Media.Term();
        }
    }

    private static void DetachDisc(bool open)
    {
        GdRomDisc? disc = _disc;
        _disc = null;
        try
        {
            if (disc is not null)
                GdRom.Media.Unmount(disc);
            GdRom.Media.SetLidOpen(open);
        }
        finally
        {
            disc?.Dispose();
        }
    }

    private static bool ReadSector(Func<int, Memory<byte>, CancellationToken, ValueTask> read,
        int frame, Memory<byte> destination)
    {
        try
        {
            ValueTask pending = read(frame, destination, default);
            if (pending.IsCompletedSuccessfully)
                pending.GetAwaiter().GetResult();
            else
                pending.AsTask().GetAwaiter().GetResult();
            return true;
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IOException or InvalidDataException)
        {
            return false;
        }
    }

    private static byte[]? ReadSubchannel(GdRomDisc disc, int frame)
    {
        try
        {
            ValueTask<byte[]?> pending = disc.ReadSubchannelAsync(frame);
            return pending.IsCompletedSuccessfully ? pending.Result : pending.AsTask().GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IOException or InvalidDataException)
        {
            return null;
        }
    }
}
