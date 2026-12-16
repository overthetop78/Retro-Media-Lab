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
    long DataOffset,
    ushort? MediumType,
    IReadOnlyList<uint> IndexLengths,
    uint Control,
    string? Isrc,
    uint CdTextCount,
    byte[] CdText);

internal sealed record CdiDescriptor(
    uint Version,
    int SessionCount,
    long DescriptorOffset,
    IReadOnlyList<CdiTrack> Tracks,
    ushort? MediumType,
    string? CatalogNumber,
    byte[] CdText);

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

        var (discMediumType, catalogNumber, discText) = ReadDiscInfo(reader, footer);
        var declaredTypes = tracks.Where(track => track.MediumType.HasValue)
            .Select(track => track.MediumType!.Value).Distinct().ToArray();
        if (declaredTypes.Length > 1 || discMediumType.HasValue &&
            declaredTypes.Any(type => type != discMediumType.Value))
            throw new InvalidDataException("The CDI medium type declarations are inconsistent.");
        return new CdiDescriptor(
            version, sessions, descriptorOffset, tracks,
            discMediumType ?? (declaredTypes.Length == 1 ? declaredTypes[0] : null), catalogNumber, discText);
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

        ushort? mediumType = null;
        if (ReadUInt32(reader, limit) == 0x80000000)
        {
            Skip(reader, 6, limit); // Capacity and reserved word in the extended track header.
            Ensure(reader, 2, limit);
            mediumType = reader.ReadUInt16();
        }

        Ensure(reader, 2, limit);
        int indexCount = reader.ReadUInt16();
        if (indexCount is < 2 or > 100)
            throw new InvalidDataException("Invalid CDI index count.");
        var indexLengths = new uint[indexCount];
        for (int i = 0; i < indexCount; i++)
            indexLengths[i] = ReadUInt32(reader, limit);
        long pregap = indexLengths[0];
        long length = indexLengths.Skip(1).Sum(value => (long)value);
        uint textBlocks = ReadUInt32(reader, limit);

        long textStart = reader.BaseStream.Position;

        const int fieldsPerBlock =
            DiscJugglerCdiConstants.CdTextFieldsPerTrackBlock;

        if (textBlocks > (limit - textStart) / fieldsPerBlock)
        {
            throw new InvalidDataException(
                DiscJugglerCdiConstants.InvalidCdTextBlockCount);
        }

        for (uint block = 0; block < textBlocks; block++)
        {
            for (int field = 0; field < fieldsPerBlock; field++)
            {
                Ensure(reader, 1, limit);

                int fieldLength = reader.ReadByte();

                Skip(reader, fieldLength, limit);
            }
        }

        int textLength = checked(
            (int)(reader.BaseStream.Position - textStart));

        reader.BaseStream.Position = textStart;

        byte[] text = reader.ReadBytes(textLength);

        if (text.Length != textLength)
        {
            throw new EndOfStreamException(
                DiscJugglerCdiConstants.IncompleteTrackCdText);
        }

        Skip(reader, 2, limit);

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
            3 => 2368,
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

        uint control = ReadUInt32(reader, limit);
        Skip(reader, 9, limit);
        Ensure(reader, 12, limit);
        string isrc = Encoding.ASCII.GetString(reader.ReadBytes(12)).TrimEnd('\0');
        uint isrcValid = ReadUInt32(reader, limit);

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
            dataOffset, mediumType, indexLengths, control,
            isrcValid != 0 && isrc.Length != 0 ? isrc : null, textBlocks, text);
    }

    private static (ushort? MediumType, string? CatalogNumber, byte[] CdText) ReadDiscInfo(BinaryReader reader, long limit)
    {
        long position = reader.BaseStream.Position;
        if (limit - position < 17)
            return (null, null, []);
        ReadOnlySpan<byte> marker = [0xff, 0xff, 0, 0, 1, 0, 0, 0, 0xff, 0xff, 0xff, 0xff];
        Span<byte> actual = stackalloc byte[12];
        reader.BaseStream.ReadExactly(actual);
        if (!actual.SequenceEqual(marker))
        {
            reader.BaseStream.Position = position;
            // The legacy track walker consumes the first byte of the final empty session.
            ReadOnlySpan<byte> emptySessionTail = [0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0xff, 0xff];
            if (limit - position < emptySessionTail.Length + 17)
                return (null, null, []);
            if (!reader.ReadBytes(emptySessionTail.Length).AsSpan().SequenceEqual(emptySessionTail))
            {
                reader.BaseStream.Position = position;
                return (null, null, []);
            }
            reader.BaseStream.ReadExactly(actual);
            if (!actual.SequenceEqual(marker))
                return (null, null, []);
        }
        Skip(reader, 4, limit);
        Ensure(reader, 1, limit);
        int filenameLength = reader.ReadByte();
        Skip(reader, filenameLength + 29L, limit);
        Ensure(reader, 2, limit);
        ushort mediumType = reader.ReadUInt16();
        Skip(reader, 4, limit);
        Ensure(reader, 1, limit);
        Skip(reader, reader.ReadByte(), limit);
        Skip(reader, 9, limit);
        Ensure(reader, 13, limit);
        string catalog = Encoding.ASCII.GetString(reader.ReadBytes(13)).TrimEnd('\0');
        uint valid = ReadUInt32(reader, limit);
        uint textLength = ReadUInt32(reader, limit);
        Ensure(reader, textLength, limit);
        byte[] text = reader.ReadBytes(checked((int)textLength));
        return (mediumType, valid != 0 && catalog.Length > 0 ? catalog : null, text);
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
