using System.IO;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.BinCue;
using RetroMediaLab.MediaEngine.Images.Writing;
using RetroMediaLab.MediaEngine.Interfaces;
using static RetroMediaLab.MediaEngine.Constants.OpticalCdAcquisitionConstants;

namespace RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;

public sealed partial class OpticalCdTrackAcquisition
{
    public Task<OpticalCdAcquisitionResult> ReadBinCueAsync(IOpticalCdTrackReader drive, string destinationCuePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationCuePath);
        string destination = Path.GetFullPath(destinationCuePath);
        if (!Path.GetExtension(destination).Equals(".cue", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A CD track export requires a .cue destination.", nameof(destinationCuePath));

        return Task.Run(() => ExportBinCueAsync(drive, destination, cancellationToken), cancellationToken);
    }

    private static async Task<OpticalCdAcquisitionResult> ExportBinCueAsync(IOpticalCdTrackReader drive, string destination, CancellationToken token)
    {
        var tracks = ParseToc(drive.ReadTableOfContents());
        var metadata = ReadAcquisitionMetadata(drive, tracks, token);
        var files = new List<CueFileDescriptor>(tracks.Length);
        var outputs = new Dictionary<string, Func<Stream, CancellationToken, Task>>(StringComparer.OrdinalIgnoreCase);
        string directory = Path.GetDirectoryName(destination)!;
        string imageName = Path.GetFileNameWithoutExtension(destination);

        for (int index = 0; index < tracks.Length - 1; index++)
        {
            token.ThrowIfCancellationRequested();
            TocTrack track = tracks[index];
            uint end = tracks[index + 1].Lba;
            OpticalTrackMode mode = track.IsAudio ? OpticalTrackMode.Audio : ReadDataMode(drive, track.Lba);
            string fileName = $"{imageName} (Track {track.Number:D2}).bin";
            var declaration = new CueTrackDeclaration(track.Number, mode, [new OpticalTrackIndex(1, 0)], isrc: metadata.Isrc.GetValueOrDefault(track.Number));
            files.Add(new CueFileDescriptor(fileName, CueFileKind.Binary, [declaration]));
            outputs.Add(Path.Combine(directory, fileName), (stream, cancellation) =>
                CopyTrackAsync(drive, track, end, stream, cancellation));
        }

        string? cdTextName = null;
        if (metadata.Packs.Count != 0)
        {
            cdTextName = imageName + CdTextFile.Extension;
            outputs.Add(Path.Combine(directory, cdTextName), (stream, cancellation) => CdTextFile.WriteAsync(metadata.Packs, stream, cancellation));
        }
        outputs.Add(destination, (stream, cancellation) =>
        {
            if (!tracks.AsSpan().SequenceEqual(ParseToc(drive.ReadTableOfContents())))
                throw new IOException("The disc table of contents changed during acquisition.");
            VerifyCdText(drive, metadata.Packs, metadata.Results, cancellation);
            return new CueSheetWriter().WriteAsync(new CueSheetDocument(files, catalogNumber: metadata.Catalog, cdTextFile: cdTextName), stream, cancellation);
        });
        await AtomicMediaFileSetWriter.WriteAsync(outputs, token, replaceExisting: false).ConfigureAwait(false);
        return new OpticalCdAcquisitionResult(outputs.Keys.ToArray(), metadata.Results, metadata.Packs);
    }

    private static async Task CopyTrackAsync(IOpticalCdTrackReader drive, TocTrack track, uint end, Stream output,
        CancellationToken cancellationToken)
    {
        for (uint lba = track.Lba; lba < end;)
        {
            cancellationToken.ThrowIfCancellationRequested();
            byte count = (byte)Math.Min(SectorsPerTransfer, end - lba);
            byte[] sectors = drive.ReadRawCdSectors(lba, count, track.IsAudio);
            if (sectors.Length != count * OpticalSectorConstants.RawSectorSize)
                throw new EndOfStreamException($"The drive returned an incomplete transfer at LBA {lba}.");
            await output.WriteAsync(sectors, cancellationToken).ConfigureAwait(false);
            lba += count;
        }
    }
}
