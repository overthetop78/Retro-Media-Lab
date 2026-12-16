using System.IO;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public static class OpticalCdTextReader
{
    public static IReadOnlyList<OpticalCdTextPack> ParseMmcResponse(
        ReadOnlySpan<byte> response)
    {
        if (response.Length < OpticalCdTextConstants.MmcHeaderSize)
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.IncompleteMmcHeader);

        int length =
            BinaryPrimitives.ReadUInt16BigEndian(response)
            + OpticalCdTextConstants.MmcLengthFieldSize;

        if (length < OpticalCdTextConstants.MmcHeaderSize ||
            length > response.Length ||
            length > OpticalCdTextConstants.MaximumMmcLength)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.InvalidMmcLength);
        }

        return ParsePacks(response.Slice(
            OpticalCdTextConstants.MmcHeaderSize,
            length - OpticalCdTextConstants.MmcHeaderSize));
    }

    public static IReadOnlyList<OpticalCdTextPack> ParsePacks(
        ReadOnlySpan<byte> data)
    {
        if (data.Length % OpticalCdTextConstants.PackSize != 0 ||
            data.Length / OpticalCdTextConstants.PackSize >
                OpticalCdTextConstants.MaximumPacks)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.InvalidPackArrayLength);
        }

        var packs = new OpticalCdTextPack[
            data.Length / OpticalCdTextConstants.PackSize];

        for (int i = 0; i < packs.Length; i++)
        {
            ReadOnlySpan<byte> raw = data.Slice(
                i * OpticalCdTextConstants.PackSize,
                OpticalCdTextConstants.PackSize);

            ushort checksum =
                BinaryPrimitives.ReadUInt16BigEndian(
                    raw[OpticalCdTextConstants.PackWithoutChecksumSize..]);

            packs[i] = new OpticalCdTextPack(
                raw[..OpticalCdTextConstants.PackWithoutChecksumSize],
                checksum);
        }

        return Array.AsReadOnly(packs);
    }

    public static ushort ComputeChecksum(
        OpticalCdTextPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);

        return OpticalSubchannelQ.ComputeChecksum(
            pack.BinaryData.Span);
    }

    public static bool? IsChecksumValid(
        OpticalCdTextPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);

        return pack.RecordedChecksum is ushort recorded
            ? recorded == ComputeChecksum(pack)
            : null;
    }
}
