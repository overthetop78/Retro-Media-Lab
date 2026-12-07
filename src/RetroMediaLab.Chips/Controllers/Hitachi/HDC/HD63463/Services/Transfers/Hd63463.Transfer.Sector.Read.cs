using RetroMediaLab.Chips.Controllers.Common.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private static IDiskSector ReadSector(
        IDiskSectors image, long index)
    {
        var read = image.ReadSectorAsync(index);

        return read.IsCompletedSuccessfully
            ? read.Result
            : read.AsTask().GetAwaiter().GetResult();
    }
}
