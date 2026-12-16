using System.IO;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.BinCue;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using RetroMediaLab.MediaEngine.Images.Writing;
using RetroMediaLab.MediaEngine.Interfaces;

namespace RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;

public sealed partial class OpticalCdTrackAcquisition
{
    public Task<OpticalCdAcquisitionResult> ReadCloneCdAsync(
        IOpticalCdTrackReader drive,
        string destinationCcdPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationCcdPath);

        string destination =
            Path.GetFullPath(destinationCcdPath);

        if (!Path.GetExtension(destination).Equals(
                DiskImageFileExtensions.Ccd,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                OpticalCdAcquisitionConstants.InvalidDestination,
                nameof(destinationCcdPath));
        }

        return Task.Run(
            () => ExportCloneCdAsync(
                drive,
                destination,
                cancellationToken),
            cancellationToken);
    }

    private static async Task<OpticalCdAcquisitionResult> ExportCloneCdAsync(IOpticalCdTrackReader drive,
        string destination, CancellationToken token)
    {
        var tracks = ParseToc(drive.ReadTableOfContents());
        byte[] fullToc = drive.ReadFullTableOfContents();
        var entries = ParseFullToc(fullToc);
        ValidateFullToc(tracks, entries);
        var metadata = ReadAcquisitionMetadata(drive, tracks, token);
        var exportPacks = metadata.Packs;
        bool preserveOriginalPacks = metadata.Packs.Any(pack => OpticalCdTextReader.IsChecksumValid(pack) is false);
        if (preserveOriginalPacks)
        {
            int index = metadata.Results.FindIndex(item => item.Kind == OpticalCdAcquisitionConstants.CdTextMetadata);
            metadata.Results[index] = metadata.Results[index] with { PreservationDiagnostic = OpticalCdAcquisitionConstants.CloneCdChecksumLoss };
        }
        string img = Path.ChangeExtension(destination, DiskImageFileExtensions.Img);
        string sub = Path.ChangeExtension(destination, DiskImageFileExtensions.Sub);
        string cdt = Path.ChangeExtension(destination, DiskImageFileExtensions.Cdt);
        string[] paths = preserveOriginalPacks ? [img, sub, cdt, destination] : [img, sub, destination];
        long sectors = tracks[^1].Lba;
        var sizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase)
        {
            [img] = checked(sectors * OpticalSectorConstants.RawSectorSize),
            [sub] = checked(sectors * OpticalSectorConstants.SubchannelSize)
        };
        await AtomicMediaFileSetWriter.WriteTogetherAsync(paths, async (streams, cancellation) =>
        {
            var declarations = await CopyCloneCdFramesAsync(drive, tracks, streams[0], streams[1], cancellation).ConfigureAwait(false);
            if (!tracks.AsSpan().SequenceEqual(ParseToc(drive.ReadTableOfContents())) ||
                !fullToc.AsSpan().SequenceEqual(drive.ReadFullTableOfContents()))
                throw new IOException(OpticalCdAcquisitionConstants.DiscChanged);
            VerifyCdText(drive, metadata.Packs, metadata.Results, cancellation);
            if (preserveOriginalPacks)
                await CdTextFile.WriteAsync(metadata.Packs, streams[2], cancellation).ConfigureAwait(false);
            var sessions = new Dictionary<int, IReadOnlyDictionary<string, int>>
                { [OpticalCdAcquisitionConstants.SessionNumber] = new Dictionary<string, int>() };
            var descriptor = new CloneCdDescriptor(CloneCdConstants.WritableVersion, OpticalCdAcquisitionConstants.SessionNumber,
                metadata.Catalog, entries, declarations.Select(track => WithIsrc(track, metadata.Isrc)).ToArray(), sessions,
                cdTextLength: checked(exportPacks.Count * OpticalCdTextConstants.PackSize), cdTextPacks: exportPacks);
            await new CloneCdDescriptorWriter().WriteAsync(descriptor, streams[^1], cancellation).ConfigureAwait(false);
        }, token, replaceExisting: false, preallocationSizes: sizes).ConfigureAwait(false);
        return new OpticalCdAcquisitionResult(paths, metadata.Results, metadata.Packs);
    }

    private static async Task<CueTrackDeclaration[]>
        CopyCloneCdFramesAsync(
            IOpticalCdTrackReader drive,
            TocTrack[] tracks,
            Stream image,
            Stream subchannel,
            CancellationToken cancellationToken)
    {
        const int rawSize =
            OpticalSectorConstants.RawSectorSize;

        const int subSize =
            OpticalSectorConstants.SubchannelSize;

        const int frameSize =
            OpticalSectorConstants.RawSectorWithSubchannelsSize;

        const int batchSize =
            OpticalCdAcquisitionConstants.SectorsPerTransfer;

        byte[] mainBuffer =
            new byte[batchSize * rawSize];

        byte[] subBuffer =
            new byte[batchSize * subSize];

        var recordedIndexes =
            new Dictionary<int, SortedDictionary<int, long>>();

        var modes =
            new OpticalTrackMode[tracks.Length - 1];

        int nextTrack = 0;
        uint end = tracks[^1].Lba;

        for (uint lba = 0; lba < end;)
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte count = (byte)Math.Min(
                (uint)batchSize,
                end - lba);

            byte[] frames =
                drive.ReadRawCdFrames(lba, count);

            if (frames.Length != count * frameSize)
            {
                throw new EndOfStreamException(
                    OpticalCdAcquisitionConstants.IncompleteTransfer);
            }

            for (int sector = 0; sector < count; sector++)
            {
                uint currentLba = lba + (uint)sector;

                ReadOnlySpan<byte> frame =
                    frames.AsSpan(
                        sector * frameSize,
                        frameSize);

                ReadOnlySpan<byte> raw = frame[..rawSize];

                ReadOnlySpan<byte> pw =
                    frame.Slice(rawSize, subSize);

                raw.CopyTo(mainBuffer.AsSpan(
                    sector * rawSize,
                    rawSize));

                OpticalSubchannelPw.Deinterleave(
                    pw,
                    subBuffer.AsSpan(
                        sector * subSize,
                        subSize));

                CollectTrackIndex(
                    currentLba,
                    pw,
                    recordedIndexes);

                if (nextTrack < modes.Length &&
                    currentLba == tracks[nextTrack].Lba)
                {
                    modes[nextTrack] =
                        tracks[nextTrack].IsAudio
                            ? OpticalTrackMode.Audio
                            : ResolveRawDataMode(raw);

                    nextTrack++;
                }
            }

            await image.WriteAsync(
                mainBuffer.AsMemory(0, count * rawSize),
                cancellationToken).ConfigureAwait(false);

            await subchannel.WriteAsync(
                subBuffer.AsMemory(0, count * subSize),
                cancellationToken).ConfigureAwait(false);

            lba += count;
        }

        var declarations =
            new CueTrackDeclaration[modes.Length];

        for (int index = 0; index < declarations.Length; index++)
        {
            TocTrack track = tracks[index];

            declarations[index] = new CueTrackDeclaration(
                track.Number,
                modes[index],
                ResolveTrackIndexes(
                    track.Number,
                    track.Lba,
                    recordedIndexes));
        }

        return declarations;
    }

    private static OpticalTrackMode ResolveRawDataMode(
        ReadOnlySpan<byte> sector)
    {
        if (sector.Length != OpticalSectorConstants.RawSectorSize)
        {
            throw new InvalidDataException(
                OpticalCdAcquisitionConstants.InvalidRawSector);
        }

        return sector[
            OpticalCdAcquisitionConstants.SectorModeOffset] switch
        {
            CloneCdConstants.Mode1 =>
                OpticalTrackMode.Mode1Raw2352,

            CloneCdConstants.Mode2 =>
                OpticalTrackMode.Mode2Raw2352,

            _ => throw new InvalidDataException(
                OpticalCdAcquisitionConstants.InvalidRawSector)
        };
    }
}
