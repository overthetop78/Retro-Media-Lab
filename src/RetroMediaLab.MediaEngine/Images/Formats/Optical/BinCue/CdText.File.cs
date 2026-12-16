using System.IO;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Images.Writing.Optical;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.BinCue;

public static class CdTextFile
{
    public const string Extension = DiskImageFileExtensions.Cdt;

    public static async Task<IReadOnlyList<OpticalCdTextPack>> ReadAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var info = new FileInfo(path);

        if (info.Length >
            OpticalCdTextConstants.MaximumMmcLength + 1)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.FileTooLarge);
        }

        byte[] data = await File.ReadAllBytesAsync(
            path,
            cancellationToken).ConfigureAwait(false);

        return Parse(data);
    }

    public static IReadOnlyList<OpticalCdTextPack> Parse(
        ReadOnlySpan<byte> data)
    {
        // Format de packs, éventuellement terminé par un octet nul.
        if (data.Length %
                OpticalCdTextConstants.PackSize == 1 &&
            data[^1] == 0)
        {
            data = data[..^1];
        }

        if (data.Length %
                OpticalCdTextConstants.PackSize == 0)
        {
            return OpticalCdTextReader.ParsePacks(data);
        }

        // Variante avec en-tête MMC.
        if (data.Length >= OpticalCdTextConstants.MmcHeaderSize)
        {
            int length =
                BinaryPrimitives.ReadUInt16BigEndian(data) +
                OpticalCdTextConstants.MmcLengthFieldSize;

            if (data.Length == length + 1 && data[^1] == 0)
                data = data[..^1];

            if (data.Length == length)
                return OpticalCdTextReader.ParseMmcResponse(data);
        }

        throw new InvalidDataException(
            OpticalCdTextDiagnostics.InvalidFileStructure);
    }

    public static Task WriteAsync(
        IReadOnlyList<OpticalCdTextPack> packs,
        Stream output,
        CancellationToken cancellationToken = default)
        => OpticalCdTextWriter.WriteAsync(packs, output, cancellationToken).AsTask();
}
