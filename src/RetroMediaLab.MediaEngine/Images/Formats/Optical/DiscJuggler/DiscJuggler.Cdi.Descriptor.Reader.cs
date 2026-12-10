using System.IO;
using System.Text;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal sealed record CdiTrack(
    int SessionNumber,
    int TrackNumber,
    uint Mode,
    int SectorSize,
    long StartFrame,
    long Pregap,
    long Length,
    long TotalLength,
    long DataOffset);

internal sealed record CdiDescriptor(
    uint Version,
    int SessionCount,
    long DescriptorOffset,
    IReadOnlyList<CdiTrack> Tracks);

internal sealed class DiscJugglerCdiDescriptorReader
{
    public CdiDescriptor Read(
        string path,
        CancellationToken cancellationToken = default)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(
            stream, Encoding.ASCII, leaveOpen: true);

        if (stream.Length < 8)
            throw new InvalidDataException("Invalid CDI footer.");

        long footer = stream.Length - 8;
        stream.Position = footer;

        uint version = reader.ReadUInt32();
        uint offset = reader.ReadUInt32();

        if (!DiscJugglerCdiConstants.IsSupportedVersion(version))
            throw new NotSupportedException(
                $"Unsupported CDI version 0x{version:X8}.");

        long descriptorOffset =
            version == DiscJugglerCdiConstants.Version35
                ? stream.Length - offset
                : offset;

        if (descriptorOffset <= 0 ||
            descriptorOffset > footer - 2)
        {
            throw new InvalidDataException(
                "Invalid CDI descriptor offset.");
        }

        stream.Position = descriptorOffset;

        ushort sessions = reader.ReadUInt16();

        if (sessions == 0 ||
            sessions > DiscJugglerCdiConstants.MaximumSessions)
        {
            throw new InvalidDataException(
                "Invalid CDI session count.");
        }

        var tracks = new List<CdiTrack>();

        long dataOffset = 0;
        int trackNumber = 0;

        for (int session = 1; session <= sessions; session++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Ensure(reader, 2, footer);

            ushort count = reader.ReadUInt16();

            if (count > DiscJugglerCdiConstants.MaximumTracks
                - trackNumber)
            {
                throw new InvalidDataException(
                    "Invalid CDI track count.");
            }

            for (int index = 0; index < count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                CdiTrack track = ReadTrack(
                    reader,
                    footer,
                    version,
                    session,
                    ++trackNumber,
                    dataOffset);

                long bytes = checked(
                    track.TotalLength * track.SectorSize);

                if (bytes > descriptorOffset - dataOffset)
                {
                    throw new InvalidDataException(
                        "CDI track overlaps its descriptor.");
                }

                tracks.Add(track);
                dataOffset = checked(dataOffset + bytes);
            }

            Skip(reader,
                version == DiscJugglerCdiConstants.Version2
                    ? 12
                    : 13,
                footer);
        }

        if (tracks.Count == 0)
            throw new InvalidDataException("CDI contains no tracks.");

        return new CdiDescriptor(
            version, sessions, descriptorOffset, tracks);
    }

    private static CdiTrack ReadTrack(
        BinaryReader reader,
        long limit,
        uint version,
        int session,
        int number,
        long dataOffset)
    {
        if (ReadUInt32(reader, limit) != 0)
            Skip(reader, 8, limit);

        ReadMarker(reader, limit);
        ReadMarker(reader, limit);

        Skip(reader, 4, limit);

        Ensure(reader, 1, limit);
        int filenameLength = reader.ReadByte();

        Skip(reader, filenameLength, limit);
        Skip(reader, 19, limit);

        if (ReadUInt32(reader, limit) == 0x80000000)
            Skip(reader, 8, limit);

        Skip(reader, 2, limit);

        long pregap = ReadUInt32(reader, limit);
        long length = ReadUInt32(reader, limit);

        Skip(reader, 6, limit);

        uint mode = ReadUInt32(reader, limit);

        Skip(reader, 12, limit);

        long startFrame = ReadUInt32(reader, limit);
        long totalLength = ReadUInt32(reader, limit);

        Skip(reader, 16, limit);

        int sectorSize = ReadUInt32(reader, limit) switch
        {
            0 => 2048,
            1 => 2336,
            2 => 2352,
            4 => 2448,
            _ => throw new NotSupportedException(
                "Unsupported CDI sector size.")
        };

        if (mode > 2)
            throw new NotSupportedException(
                "Unsupported CDI track mode.");

        if (length <= 0 ||
            totalLength < checked(pregap + length))
        {
            throw new InvalidDataException(
                "Invalid CDI track dimensions.");
        }

        Skip(reader, 29, limit);

        if (version != DiscJugglerCdiConstants.Version2)
        {
            Skip(reader, 5, limit);

            if (ReadUInt32(reader, limit) == uint.MaxValue)
                Skip(reader, 78, limit);
        }

        return new CdiTrack(
            session,
            number,
            mode,
            sectorSize,
            startFrame,
            pregap,
            length,
            totalLength,
            dataOffset);
    }

    private static void ReadMarker(
        BinaryReader reader,
        long limit)
    {
        Ensure(reader, 10, limit);

        Span<byte> marker = stackalloc byte[10];
        reader.BaseStream.ReadExactly(marker);

        if (!marker.SequenceEqual(
                DiscJugglerCdiConstants.TrackMarker))
        {
            throw new InvalidDataException(
                "Invalid CDI track marker.");
        }
    }

    private static uint ReadUInt32(
        BinaryReader reader,
        long limit)
    {
        Ensure(reader, 4, limit);
        return reader.ReadUInt32();
    }

    private static void Skip(
        BinaryReader reader,
        long length,
        long limit)
    {
        Ensure(reader, length, limit);
        reader.BaseStream.Position += length;
    }

    private static void Ensure(
        BinaryReader reader,
        long length,
        long limit)
    {
        if (length < 0 ||
            reader.BaseStream.Position > limit - length)
        {
            throw new InvalidDataException(
                "Truncated CDI descriptor.");
        }
    }
}
