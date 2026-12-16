using System.IO;
using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;

namespace RetroMediaLab.MediaEngine.Images.Writing.Optical;

public static class OpticalCdTextWriter
{
    public static byte[] Serialize(
        IReadOnlyList<OpticalCdTextPack> packs,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(packs);

        if (packs.Count > OpticalCdTextConstants.MaximumPacks)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.TooManyPacks);
        }

        byte[] buffer = new byte[
            checked(packs.Count * OpticalCdTextConstants.PackSize)];

        for (int i = 0; i < packs.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            OpticalCdTextPack pack = packs[i];

            Span<byte> destination = buffer.AsSpan(
                i * OpticalCdTextConstants.PackSize,
                OpticalCdTextConstants.PackSize);

            pack.BinaryData.Span.CopyTo(destination);

            ushort checksum = pack.RecordedChecksum ??
                OpticalCdTextReader.ComputeChecksum(pack);

            BinaryPrimitives.WriteUInt16BigEndian(
                destination[
                    OpticalCdTextConstants.PackWithoutChecksumSize..],
                checksum);
        }

        return buffer;
    }

    public static ValueTask WriteAsync(
        IReadOnlyList<OpticalCdTextPack> packs,
        Stream output,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);

        byte[] data = Serialize(
            packs,
            cancellationToken);

        return output.WriteAsync(
            data.AsMemory(),
            cancellationToken);
    }
}
