using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

/// <summary>Owns read handles for an operation on a borrowed optical document.</summary>
public sealed class OpticalReadSession : IDisposable
{
    private readonly List<IDisposable> _leases = [];
    public OpticalReadSession(MediaImageDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.Representation is not
            OpticalMediaImageRepresentation
            {
                Tracks: { } tracks
            })
        {
            return;
        }

        bool ready = false;

        try
        {
            foreach (var source in tracks
                .SelectMany(track => new[]
                {
                    track.DataSource,
                    track.SubchannelSource,
                    track.PregapSubchannels?.Source
                })
                .Select(Unwrap)
                .OfType<FileRandomAccessData>()
                .Distinct())
            {
                _leases.Add(source.LeaseForOpticalSession());
            }

            ready = true;
        }
        finally
        {
            if (!ready)
                Dispose();
        }
    }
    private static RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData? Unwrap(RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData? source)
    {
        while (true)
        {
            if (source is MediaDriveRandomAccessData mechanics) source = mechanics.Source;
            else if (source is OpticalSubchannelData channels) source = channels.Source;
            else return source;
        }
    }
    public void Dispose()
    {
        try { foreach (var lease in _leases) lease.Dispose(); }
        finally { _leases.Clear(); }
    }
}
