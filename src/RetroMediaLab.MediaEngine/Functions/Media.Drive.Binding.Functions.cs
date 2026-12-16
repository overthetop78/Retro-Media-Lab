using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Models.Blocks;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using RetroMediaLab.MediaEngine.Images.Models.Sectors;
using RetroMediaLab.MediaEngine.Images.Reading.Sources;
using RetroMediaLab.MediaEngine.Interfaces;

namespace RetroMediaLab.MediaEngine.Functions;

/// <summary>Associe les accès des représentations aux adresses du média, indépendamment du conteneur.</summary>
internal static class MediaDriveBindingFunctions
{
    internal static IMediaImageRepresentation Bind(IMediaDriveMechanics? drive, IMediaImageRepresentation representation, bool writing)
    {
        if (drive is null) return representation;
        return representation switch
        {
            SectorMediaImageRepresentation sectors => BindSectors(drive, sectors, writing),
            BlockMediaImageRepresentation blocks => BindBlocks(drive, blocks, writing),
            OpticalMediaImageRepresentation optical when optical.Tracks is not null => BindOptical(drive, optical, writing),
            _ => representation
        };
    }

    private static SectorMediaImageRepresentation BindSectors(IMediaDriveMechanics drive, SectorMediaImageRepresentation representation, bool writing)
    {
        var image = representation.Image;
        if (image.AvailableBlocks.All(block => block.Data is MediaDriveSectorData data && data.Drive == drive && data.Writing == writing)) return representation;
        return new(image.WithDataAccess(block => new MediaDriveSectorData(block.Data, drive,
            block.Address.Cylinder >= 0 && block.Address.Head >= 0
                ? new(block.Address.Cylinder, block.Address.Head, block.Address.Number)
                : new(0, 0, LogicalBlock: block.LogicalBlock), writing)));
    }
    private static BlockMediaImageRepresentation BindBlocks(IMediaDriveMechanics drive, BlockMediaImageRepresentation image, bool writing)
    {
        if (image.Drive == drive && image.DriveWriting == writing) return image;
        var ranges = image.Ranges.Select(range => range.Source is null ? range : new MediaDataRange(range.Address, range.Length, range.Kind,
            new MediaDriveRandomAccessData(range.Source, drive,
                offset => BlockPosition(image, checked(range.Address + offset - range.SourceOffset)),
                offset => BlockContiguousLength(image, checked(range.Address + offset - range.SourceOffset)), writing), range.SourceOffset)).ToArray();
        return new(image.Capacity, image.LogicalBlockSize, ranges, image.Geometry) { Drive = drive, DriveWriting = writing };
    }

    internal static MediaDrivePosition BlockPosition(BlockMediaImageRepresentation image, long address)
    {
        if (image.Geometry is not { Heads: > 0, SectorsPerTrack: > 0 } geometry)
            return new(0, 0, LogicalBlock: address / image.LogicalBlockSize);
        var sector = address / geometry.SectorSize;
        return new(checked((int)(sector / geometry.SectorsPerTrack / geometry.Heads)),
            (int)(sector / geometry.SectorsPerTrack % geometry.Heads), (int)(sector % geometry.SectorsPerTrack));
    }

    internal static long BlockContiguousLength(BlockMediaImageRepresentation image, long address)
    {
        if (image.Geometry is not { SectorsPerTrack: > 0 } geometry) return image.Capacity - address;
        var unit = checked((long)geometry.SectorsPerTrack * geometry.SectorSize);
        return unit - address % unit;
    }

    private static OpticalMediaImageRepresentation BindOptical(
        IMediaDriveMechanics drive,
        OpticalMediaImageRepresentation image,
        bool writing)
    {
        if (image.Tracks!.All(track =>
                track.DataSource is MediaDriveRandomAccessData source &&
                source.Drive == drive &&
                source.Writing == writing))
        {
            return image;
        }

        var tracks = image.Tracks!
            .Select(track => BindOpticalTrack(drive, track, writing))
            .ToArray();

        return new OpticalMediaImageRepresentation(
            image.LogicalLength,
            tracks,
            image.LayerCount,
            image.FaceCount,
            image.AssociatedFiles,
            image.CdTextPacks);
    }

    private static OpticalTrackDescriptor BindOpticalTrack(
        IMediaDriveMechanics drive,
        OpticalTrackDescriptor track,
        bool writing)
    {
        var dataSource = new MediaDriveRandomAccessData(
            track.DataSource,
            drive,
            offset => GetOpticalPosition(track, offset),
            offset => GetOpticalContiguousLength(track, offset),
            writing);

        var subchannels = track.SubchannelSource is { } source
            ? new MediaDriveRandomAccessData(
                source,
                drive,
                offset => new(
                    0,
                    0,
                    LogicalBlock: track.FirstSector +
                        (offset - track.SubchannelSourceOffset) /
                        track.SubchannelStride),
                offset => track.SubchannelStride -
                    (offset - track.SubchannelSourceOffset) %
                    track.SubchannelStride,
                writing)
            : null;

        OpticalSubchannelStorage? pregapSubchannels = null;

        if (track.PregapSubchannels is { } pregap)
        {
            var pregapSource = new MediaDriveRandomAccessData(
                pregap.Source,
                drive,
                offset => new(
                    0,
                    0,
                    LogicalBlock: track.FirstSector -
                        pregap.SectorCount +
                        (offset - pregap.SourceOffset) /
                        pregap.Stride),
                offset => pregap.Stride -
                    (offset - pregap.SourceOffset) %
                    pregap.Stride,
                writing);

            pregapSubchannels = new OpticalSubchannelStorage(
                pregapSource,
                pregap.SourceOffset,
                pregap.SectorCount,
                pregap.BytesPerSector,
                pregap.Stride);
        }

        return new OpticalTrackDescriptor(
            track.SessionNumber,
            track.TrackNumber,
            track.Mode,
            track.FirstSector,
            track.SectorCount,
            track.StoredSectorSize,
            track.UserDataOffset,
            track.UserDataLength,
            dataSource,
            track.SourceOffset,
            track.Indexes,
            track.PregapSectors,
            track.PostgapSectors,
            track.Flags,
            track.CatalogNumber,
            track.Isrc,
            subchannels,
            track.SubchannelSourceOffset,
            track.SubchannelBytesPerSector,
            track.StoredPregapSectors,
            track.StoredPregapSourceOffset,
            track.SubchannelStride,
            pregapSubchannels,
            track.StoredPregapMode,
            track.StoredPregapUserDataOffset)
        {
            Metadata = track.Metadata
        };
    }

    private static MediaDrivePosition GetOpticalPosition(
        OpticalTrackDescriptor track,
        long offset)
    {
        long size = track.StoredSectorSize;

        if (track.StoredPregapSourceOffset is { } pregapOffset)
        {
            long relative = offset - pregapOffset;

            if ((ulong)relative <
                (ulong)(track.StoredPregapSectors * size))
            {
                return new MediaDrivePosition(
                    0,
                    0,
                    LogicalBlock:
                        track.FirstSector -
                        track.StoredPregapSectors +
                        relative / size);
            }
        }

        return new MediaDrivePosition(
            0,
            0,
            LogicalBlock:
                track.FirstSector +
                (offset - track.SourceOffset) / size);
    }

    private static long GetOpticalContiguousLength(
        OpticalTrackDescriptor track,
        long offset)
    {
        long size = track.StoredSectorSize;

        if (track.StoredPregapSourceOffset is { } pregapOffset)
        {
            long relative = offset - pregapOffset;

            if ((ulong)relative <
                (ulong)(track.StoredPregapSectors * size))
            {
                return size - relative % size;
            }
        }

        return size -
            (offset - track.SourceOffset) % size;
    }
}
