using System.IO;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;

namespace RetroMediaLab.App.Services.DiskImages.Visualization;

internal sealed partial class MediaVisualizationController
{
    private CancellationTokenSource? _opticalSectorRead;
    private OpticalReadSession? _opticalReadSession;
    private void ReleaseOpticalReadSession()
    {
        CancelOpticalSectorRead();
        var previous = _opticalReadSession; _opticalReadSession = null;
        previous?.Dispose();
    }

    private void CancelOpticalSectorRead() => _opticalSectorRead?.Cancel();

    private async void HandleOpticalSectorRequested(int trackNumber, long lba)
    {
        CancelOpticalSectorRead();
        if (_opticalDocument?.Representation is not OpticalMediaImageRepresentation { Tracks: { } tracks })
            return;
        var track = tracks.FirstOrDefault(track => track.TrackNumber == trackNumber);
        if (track is null) return;
        var cancellation = new CancellationTokenSource();
        _opticalSectorRead = cancellation;
        try
        {
            _opticalReadSession ??= new OpticalReadSession(_opticalDocument);
            long relative = checked(lba - track.FirstSector);
            var reader = new OpticalSectorReader();
            var bytes = new byte[track.StoredSectorSize];
            await reader.ReadStoredSectorAsync(track, relative, bytes, cancellation.Token);
            byte[]? subchannels = relative >= 0 ? await reader.ReadSubchannelAsync(track, relative, cancellation.Token) : null;
            var integrity = OpticalSectorIntegrity.Analyze(track.Mode, bytes);
            string State(bool? valid) => _localize(valid is null ? "Visual.IntegrityUnavailable" : valid.Value ? "Visual.ChecksumValid" : "Visual.ChecksumInvalid", []);
            if (!cancellation.IsCancellationRequested)
                _opticalView.SetSectorContents(bytes, $"{track.Mode} · EDC {State(integrity.EdcValid)} · ECC {State(integrity.EccValid)}", subchannels);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (ObjectDisposedException) when (cancellation.IsCancellationRequested) { }
        catch (Exception exception) when (exception is IOException or ArgumentException or OverflowException or NotSupportedException)
        {
            if (!cancellation.IsCancellationRequested)
                _opticalView.SetSectorContents([], exception.Message);
        }
        finally
        {
            if (ReferenceEquals(_opticalSectorRead, cancellation)) _opticalSectorRead = null;
            cancellation.Dispose();
        }
    }
}
