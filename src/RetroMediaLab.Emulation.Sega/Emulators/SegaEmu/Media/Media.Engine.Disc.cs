using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;

/// <summary>Adapts already decoded MediaEngine optical tracks to the emulated drive.</summary>
internal sealed class MediaEngineDisc : ICdDriveMedia, IDisposable
{
    private readonly IEmulationOpticalDisc _image;
    private readonly IEmulationOpticalTrack[] _tracks;
    private readonly CdTrack[] _driveTracks;
    private readonly CancellationToken _cancellation;
    private bool _disposed;
    public IReadOnlyList<CdTrack> Tracks => _driveTracks;
    public int LeadOutLba { get; }
    public bool HasSubchannel => _tracks.Any(track => track.HasSubchannels);
    public bool HasLoopInformation => _tracks.Any(track => track.LoopMode != 0);
    public string FormatId => _image.FormatId;

    private MediaEngineDisc(IEmulationOpticalDisc image, CancellationToken cancellation)
    {
        if (image.MediaProfile is MegaCdMediaDiagnostics.DvdProfile or MegaCdMediaDiagnostics.GdRomProfile) throw new NotSupportedException(MegaCdMediaDiagnostics.CdProfileRequired);
        _image = image; _cancellation = cancellation;
        _tracks = image.Tracks.ToArray();
        if (_tracks.Length > MegaCdCdcConstants.MaximumTracks || _tracks[0].IsAudio) throw new InvalidDataException(MegaCdMediaDiagnostics.InvalidTrackLayout);
        _driveTracks = new CdTrack[_tracks.Length];
        for (int i = 0; i < _tracks.Length; i++)
        {
            IEmulationOpticalTrack track = _tracks[i];
            int start = checked((int)track.FirstSector);
            int end = checked(start + (int)track.SectorCount);
            int type = track.IsAudio ? MegaCdCdcConstants.AudioTrackType : track.IsMode2 ? MegaCdCdcConstants.Mode2TrackType : MegaCdCdcConstants.Mode1TrackType;
            _driveTracks[i] = new(start,end,type,track.LoopMode,track.LoopOffset);
        }
        LeadOutLba = checked(_driveTracks[^1].EndLba + (int)_tracks[^1].PostgapSectors);
    }

    public static async Task<MediaEngineDisc> OpenAsync(string path, CancellationToken cancellation, bool precache = false)
    {
        IEmulationOpticalDisc image = await EmulationSdk.MediaProcessing.OpenOpticalDiscAsync(path,cancellation,includeCompanionAudio:true).ConfigureAwait(false);
        bool transferred = false;
        try
        {
            if (precache) await image.PrecacheAsync(cancellation).ConfigureAwait(false);
            MediaEngineDisc disc = new(image, cancellation); transferred = true; return disc;
        }
        finally { if (!transferred) image.Dispose(); }
    }
    public void ReadHeader(Span<byte> destination)
    {
        CheckAlive();
        if (destination.Length > MegaCdCdcConstants.HeaderDataSize) throw new ArgumentException(MegaCdMediaDiagnostics.HeaderTooLong, nameof(destination));
        _image.ReadDataSector(_tracks[0].FirstSector, destination, [], _cancellation);
    }
    public void ReadData(int lba, Span<byte> destination, Span<byte> subheader)
    {
        CheckAlive();
        _image.ReadDataSector(lba, destination, subheader, _cancellation);
    }
    public void ReadRaw(int track, int lba, Memory<byte> destination)
    {
        CheckAlive();
        ValueTask read = _image.ReadRawSectorAsync(
            track, lba - _tracks[track].FirstSector,
            checked((uint)(lba + MegaCdCdcConstants.OpticalLeadInSectors)),
            destination, _cancellation);
        if (read.IsCompletedSuccessfully)
            read.GetAwaiter().GetResult();
        else
            read.AsTask().GetAwaiter().GetResult();
    }
    public int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination)
    {
        CheckAlive();
        return _image.ReadAudio(trackIndex, sampleFrame, destination, _cancellation);
    }
    public void ReadSubchannel(int lba, Span<byte> destination)
    {
        CheckAlive();
        _image.ReadSubchannel(lba, destination, _cancellation);
    }
    private void CheckAlive() { ObjectDisposedException.ThrowIf(_disposed,this); _cancellation.ThrowIfCancellationRequested(); }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; _image.Dispose();
    }
}
