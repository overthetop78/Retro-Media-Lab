using System.IO;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private byte[] _writeSectorBuffer = [];

    private void StoreFragment(ReadOnlySpan<byte> data)
    {
        var image = Image!;
        var sectorSize = image.SectorSize;
        var address = FragmentAddress(image);

        var index = Math.DivRem(
            address, sectorSize, out var offset);

        if (sectorSize == Hd63463Constants.SectorBytes)
        {
            image.WriteSector(index, data);
            return;
        }

        var sector = ReadSector(image, index);

        if (sector.Data.Length != sectorSize)
            throw new InvalidDataException();

        if (_writeSectorBuffer.Length < sectorSize)
            _writeSectorBuffer = new byte[sectorSize];

        var original = _writeSectorBuffer.AsSpan(0, sectorSize);
        sector.Data.Span.CopyTo(original);
        data.CopyTo(original.Slice((int)offset, Hd63463Constants.SectorBytes));
        image.WriteSector(index, original);
    }
}