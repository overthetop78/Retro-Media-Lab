using System.IO;
using System.Globalization;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using RetroMediaLab.MediaEngine.Images.Writing.Optical;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

internal static class DiscJugglerCdiCdText
{
    public static bool TryReadDiscPacks(
        ReadOnlySpan<byte> data,
        out IReadOnlyList<OpticalCdTextPack> packs)
    {
        packs = [];

        if (data.IsEmpty)
            return true;

        if (data.Length % OpticalCdTextConstants.PackSize != 0 ||
            data.Length / OpticalCdTextConstants.PackSize >
                OpticalCdTextConstants.MaximumPacks)
        {
            return false;
        }

        for (int offset = 0;
             offset < data.Length;
             offset += OpticalCdTextConstants.PackSize)
        {
            byte type = data[offset];

            if (type is < OpticalCdTextConstants.Title
                or > OpticalCdTextConstants.SizeInformation)
            {
                return false;
            }
        }

        packs = OpticalCdTextReader.ParsePacks(data);

        return true;
    }

    public static bool ValidateTrackBlocks(
        uint blockCount,
        ReadOnlySpan<byte> data)
    {
        const int fields =
            DiscJugglerCdiConstants.CdTextFieldsPerTrackBlock;

        if (blockCount > (uint)(data.Length / fields))
            return false;

        int offset = 0;

        for (uint block = 0; block < blockCount; block++)
        {
            for (int field = 0; field < fields; field++)
            {
                if (offset >= data.Length)
                    return false;

                int length = data[offset++];

                if (length > data.Length - offset)
                    return false;

                offset += length;
            }
        }

        return offset == data.Length;
    }

    public static bool TryGetTrackBlocks(
        IReadOnlyDictionary<string, string> metadata,
        out uint blockCount,
        out byte[] data)
    {
        blockCount = 0;
        data = [];

        bool hasCount = metadata.TryGetValue(
            DiscJugglerCdiConstants.TrackCdTextCountMetadataKey,
            out string? countValue);

        bool hasData = metadata.TryGetValue(
            DiscJugglerCdiConstants.TrackCdTextMetadataKey,
            out string? dataValue);

        if (!hasCount && !hasData)
            return true;

        if (!hasCount || !hasData ||
            !uint.TryParse(
                countValue,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out blockCount))
        {
            return false;
        }

        try
        {
            data = Convert.FromBase64String(dataValue!);
        }
        catch (FormatException)
        {
            return false;
        }

        return ValidateTrackBlocks(
            blockCount,
            data);
    }

    public static byte[] ResolveDiscData(
        IReadOnlyList<OpticalCdTextPack> packs,
        IReadOnlyDictionary<string, string> metadata)
    {
        bool hasNativeData = metadata.TryGetValue(
            DiscJugglerCdiConstants.DiscCdTextMetadataKey,
            out var native);

        if (!hasNativeData)
            return OpticalCdTextWriter.Serialize(packs);

        byte[] rawData = Convert.FromBase64String(native!);

        if (packs.Count == 0)
            return rawData;

        byte[] serialized = OpticalCdTextWriter.Serialize(packs);

        if (!rawData.AsSpan().SequenceEqual(serialized))
        {
            throw new InvalidDataException(
                DiscJugglerCdiConstants.ConflictingCdText);
        }

        return serialized;
    }
}
