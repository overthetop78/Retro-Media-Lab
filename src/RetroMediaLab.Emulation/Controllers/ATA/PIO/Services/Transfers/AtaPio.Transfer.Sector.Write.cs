using System.Buffers;
using System.IO;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void WriteBlock(
        long block,
        ReadOnlySpan<byte> source)
    {
        var image = Current.Image!;
        var sectorSize = image.SectorSize;

        if (sectorSize == C.SectorBytes &&
            source.Length == C.SectorBytes)
        {
            image.WriteSector(block, source);
            return;
        }

        var address = block * C.SectorBytes;

        while (!source.IsEmpty)
        {
            var index = Math.DivRem(
                address,
                sectorSize,
                out var remainder);

            var offset = (int)remainder;

            var length = Math.Min(
                source.Length,
                sectorSize - offset);

            if (offset == 0 && length == sectorSize)
            {
                image.WriteSector(
                    index,
                    source[..length]);
            }
            else
            {
                WritePartialSector(
                    image,
                    index,
                    sectorSize,
                    offset,
                    source[..length]);
            }

            source = source[length..];
            address += length;
        }
    }

    private static void WritePartialSector(
        IDiskSectors image,
        long index,
        int sectorSize,
        int offset,
        ReadOnlySpan<byte> source)
    {
        var sector = ReadSector(image, index);

        if (sector.Data.Length != sectorSize)
            throw new InvalidDataException();

        var rented = ArrayPool<byte>.Shared.Rent(sectorSize);

        try
        {
            var buffer = rented.AsSpan(0, sectorSize);

            sector.Data.Span.CopyTo(buffer);
            source.CopyTo(buffer[offset..]);

            image.WriteSector(index, buffer);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
