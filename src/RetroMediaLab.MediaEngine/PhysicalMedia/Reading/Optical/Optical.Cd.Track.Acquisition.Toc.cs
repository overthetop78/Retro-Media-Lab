using System.IO;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Interfaces;
using static RetroMediaLab.MediaEngine.Constants.OpticalCdAcquisitionConstants;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;

public sealed partial class OpticalCdTrackAcquisition
{
    private static CloneCdTocEntry[] ParseFullToc(
    ReadOnlySpan<byte> toc)
{
    const int headerSize =
        OpticalCdAcquisitionConstants.FullTocHeaderSize;

    const int entrySize =
        OpticalCdAcquisitionConstants.FullTocEntrySize;

    if (toc.Length < headerSize)
    {
        throw new InvalidDataException(
            OpticalCdAcquisitionConstants.InvalidFullToc);
    }

    int length =
        BinaryPrimitives.ReadUInt16BigEndian(toc) +
        OpticalCdAcquisitionConstants.TocLengthFieldSize;

    if (length != toc.Length ||
        length <= headerSize ||
        (length - headerSize) % entrySize != 0)
    {
        throw new InvalidDataException(
            OpticalCdAcquisitionConstants.InvalidFullToc);
    }

    if (toc[OpticalCdAcquisitionConstants.FirstSessionOffset] != 1 ||
        toc[OpticalCdAcquisitionConstants.LastSessionOffset] != 1)
    {
        throw new NotSupportedException(
            OpticalCdAcquisitionConstants.UnsupportedSessionLayout);
    }

    var entries = new CloneCdTocEntry[
        (length - headerSize) / entrySize];

    for (int i = 0; i < entries.Length; i++)
    {
        ReadOnlySpan<byte> entry = toc.Slice(
            headerSize + i * entrySize,
            entrySize);

        int session = entry[0];

        if (session != OpticalCdAcquisitionConstants.SessionNumber)
        {
            throw new NotSupportedException(
                OpticalCdAcquisitionConstants.UnsupportedSessionLayout);
        }

        entries[i] = new CloneCdTocEntry(
            i,
            session,
            entry[3],
            entry[1] >> OpticalCdAcquisitionConstants.AdrShift,
            entry[1] & OpticalCdAcquisitionConstants.NibbleMask,
            entry[2],
            entry[4],
            entry[5],
            entry[6],
            MsfToLba(entry[4], entry[5], entry[6]),
            entry[7],
            entry[8],
            entry[9],
            entry[10],
            MsfToLba(entry[8], entry[9], entry[10]));
    }

    return entries;
}

private static long MsfToLba(
    int minute,
    int second,
    int frame)
{
    return ((long)minute *
        OpticalCdAcquisitionConstants.SecondsPerMinute +
        second) *
        OpticalCdAcquisitionConstants.FramesPerSecond +
        frame -
        OpticalSectorConstants.CdLeadInSectors;
}

    private static void ValidateFullToc(
    TocTrack[] tracks,
    CloneCdTocEntry[] entries)
{
    var first = entries.SingleOrDefault(
        entry => entry.Point ==
            OpticalCdAcquisitionConstants.FirstTrackPoint &&
            entry.Adr ==
            OpticalCdAcquisitionConstants.PositionAdr);

    var last = entries.SingleOrDefault(
        entry => entry.Point ==
            OpticalCdAcquisitionConstants.LastTrackPoint &&
            entry.Adr ==
            OpticalCdAcquisitionConstants.PositionAdr);

    var leadOut = entries.SingleOrDefault(
        entry => entry.Point ==
            OpticalCdAcquisitionConstants.LeadOutPoint &&
            entry.Adr ==
            OpticalCdAcquisitionConstants.PositionAdr);

    if (first is null ||
        last is null ||
        leadOut is null ||
        first.PointMinute != tracks[0].Number ||
        last.PointMinute != tracks[^2].Number ||
        leadOut.PointLba != tracks[^1].Lba)
    {
        throw new InvalidDataException(
            OpticalCdAcquisitionConstants.InconsistentToc);
    }

    for (int i = 0; i < tracks.Length - 1; i++)
    {
        TocTrack track = tracks[i];

        var entry = entries.SingleOrDefault(
            item => item.Point == track.Number &&
                item.Adr ==
                OpticalCdAcquisitionConstants.PositionAdr);

        if (entry is null ||
            entry.PointLba != track.Lba ||
            ((entry.Control &
                OpticalCdAcquisitionConstants.DataTrackMask) == 0)
                != track.IsAudio)
        {
            throw new InvalidDataException(
                OpticalCdAcquisitionConstants.InconsistentToc);
        }
    }
}

    private static OpticalTrackMode ReadDataMode(IOpticalCdTrackReader drive, uint lba)
    {
        byte[] sector = drive.ReadRawCdSectors(lba, 1, audio: false);
        if (sector.Length != OpticalSectorConstants.RawSectorSize)
            throw new InvalidDataException($"LBA {lba} has an invalid raw sector length.");
        return sector[15] switch
        {
            1 => OpticalTrackMode.Mode1Raw2352,
            2 => OpticalTrackMode.Mode2Raw2352,
            _ => throw new InvalidDataException($"LBA {lba} does not contain a Mode 1 or Mode 2 sector header.")
        };
    }

    private static TocTrack[] ParseToc(ReadOnlySpan<byte> toc)
    {
        if (toc.Length < FullTocHeaderSize)
            throw new InvalidDataException("The CD table of contents header is incomplete.");
        int length = BinaryPrimitives.ReadUInt16BigEndian(toc) + 2;
        int first = toc[2];
        int last = toc[3];
        if (length > toc.Length || first < 1 || last < first || last > 99 ||
            length != FullTocHeaderSize + (last - first + 2) * TocEntrySize)
            throw new InvalidDataException("The CD table of contents has invalid track bounds.");

        var tracks = new TocTrack[last - first + 2];
        for (int index = 0; index < tracks.Length; index++)
        {
            var entry = toc.Slice(FullTocHeaderSize + index * TocEntrySize, TocEntrySize);
            int number = entry[2];
            uint lba = BinaryPrimitives.ReadUInt32BigEndian(entry[4..]);
            if (number != (index == tracks.Length - 1 ? LeadOut : first + index) ||
                (index > 0 && lba <= tracks[index - 1].Lba))
                throw new InvalidDataException("CD track entries or lead-out are out of order.");
            tracks[index] = new TocTrack(number, lba, (entry[1] & DataTrackMask) == 0);
        }
        if (first != 1 || tracks[0].Lba != 0)
            throw new NotSupportedException("This acquisition requires a single CD session beginning at track 1, LBA 0.");
        return tracks;
    }

    private readonly record struct TocTrack(int Number, uint Lba, bool IsAudio);
}
