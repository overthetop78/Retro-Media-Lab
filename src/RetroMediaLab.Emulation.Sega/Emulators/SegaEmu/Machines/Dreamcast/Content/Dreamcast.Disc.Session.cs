using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using GdRomDisc = RetroMediaLab.Emulation.Interfaces.IEmulationGdRomDisc;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastDiscSession : IDisposable
{
    private readonly GdRomMedia _media;
    internal DreamcastDiscSession(GdRomMedia media) => _media = media;
    private GdRomDisc? _disc;
    internal Func<bool>? PrecacheEnabled { private get; set; }

    internal Stream? OpenRootFile(uint volumeFrameAddress, string name) =>
        _disc?.OpenRootFile(checked((int)volumeFrameAddress), name);

    internal void Unload()
    {
        DetachDisc(false);
        _media.BeginDiscSwap();
    }

    internal bool TryLoad(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        try
        {
            MountDisk(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning(ErrorMessages.MediaRefused() + Environment.NewLine + exception.Message);
            return false;
        }
    }

    internal void InsertDisk(string path)
    {
        MountDisk(path);
        _media.BeginDiscSwap();
    }

    private void MountDisk(string path)
    {
        GdRomDisc? disc = null;
        GdRomDisc? previous = _disc;
        bool mounted = false;
        try
        {
            disc = EmulationSdk.MediaProcessing.OpenGdRomDiscAsync(path).GetAwaiter().GetResult();
            if (PrecacheEnabled?.Invoke() == true)
                disc.PrecacheAsync().GetAwaiter().GetResult();

            var sourceTracks = disc.Tracks;
            var tracks = new GdRomMediaTrack[sourceTracks.Count];
            bool hasSubchannels = false;
            bool allAudio = true;
            for (int index = 0; index < tracks.Length; index++)
            {
                var track = sourceTracks[index];
                bool isAudio = track.IsAudio;
                tracks[index] = new GdRomMediaTrack(track.SessionNumber, track.TrackNumber,
                    checked((uint)(track.FirstSector + GdRomDisc.FirstFrameAddress)),
                    checked((uint)(track.FirstSector + track.SectorCount + GdRomDisc.FirstFrameAddress)), isAudio);
                if (!hasSubchannels)
                    hasSubchannels = track.HasSubchannels;
                allAudio &= isAudio;
            }
            GdRomDiscType discType = disc.IsGdRom ? GdRomDiscType.GdRom
                : disc.IsXa ? GdRomDiscType.CdRom_XA
                : allAudio ? GdRomDiscType.CdDA : GdRomDiscType.CdRom;
            Func<int, Memory<byte>, CancellationToken, ValueTask> data = disc.ReadDataSectorAsync;
            Func<int, Memory<byte>, CancellationToken, ValueTask> audio = disc.ReadAudioSectorAsync;
            Func<int, Memory<byte>, CancellationToken, ValueTask> raw = disc.ReadRawSectorAsync;
            _media.Mount(disc, tracks,
                (frame, destination) => ReadSector(data, frame, destination),
                (frame, destination) => ReadSector(audio, frame, destination),
                (frame, destination) => ReadSector(raw, frame, destination),
                hasSubchannels ? frame => ReadSubchannel(disc, frame) : null,
                discType);
            _disc = disc;
            mounted = true;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            Unload();
            throw;
        }
        finally
        {
            if (mounted)
                previous?.Dispose();
            else if (disc is not null)
            {
                try
                {
                    _media.Unmount(disc);
                }
                finally
                {
                    disc.Dispose();
                }
            }
        }
    }

    internal void OpenLid() => DetachDisc(true);

    public void Dispose()
    {
        if (_disc is not null)
            DetachDisc(false);
    }

    private void DetachDisc(bool open)
    {
        GdRomDisc? disc = _disc;
        _disc = null;
        try
        {
            _media.Unmount(disc, open);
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
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IOException or UnauthorizedAccessException)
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
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
