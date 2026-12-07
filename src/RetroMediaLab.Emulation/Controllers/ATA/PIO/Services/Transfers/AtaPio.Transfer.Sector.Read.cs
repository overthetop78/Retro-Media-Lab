using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using System.IO;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private bool ReadBlock(
        long block,
        Span<byte> destination)
    {
        var image = Current.Image!;
        var sectorSize = image.SectorSize;

        if (sectorSize == C.SectorBytes &&
            destination.Length == C.SectorBytes)
        {
            var sector = ReadSector(image, block);

            var data = sector.Data.Span;

            if (data.Length != sectorSize)
                throw new InvalidDataException();

            data.CopyTo(destination);

            return sector.IntegrityValid != false;
        }

        var address = block * C.SectorBytes;
        var valid = true;

        while (!destination.IsEmpty)
        {
            var index = Math.DivRem(
                address,
                sectorSize,
                out var remainder);

            var sector = ReadSector(image, index);

            var data = sector.Data.Span;

            if (data.Length != sectorSize)
                throw new InvalidDataException();

            valid &= sector.IntegrityValid != false;

            var offset = (int)remainder;

            var length = Math.Min(
                destination.Length,
                sectorSize - offset);

            data.Slice(offset, length)
                .CopyTo(destination);

            destination = destination[length..];
            address += length;
        }

        return valid;
    }

    private static IDiskSector ReadSector(
        IDiskSectors image,
        long index)
    {
        var read = image.ReadSectorAsync(index);

        return read.IsCompletedSuccessfully
            ? read.Result
            : read.AsTask().GetAwaiter().GetResult();
    }
}
