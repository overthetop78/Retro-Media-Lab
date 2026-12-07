using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void StoreFragment(ReadOnlySpan<byte> data)
    {
        var image = Image!;
        var offset = checked(FragmentAddress(image));
        var index = offset / image.SectorSize;
        if (image.SectorSize == C.SectorBytes) image.WriteSector(index, data);
        else
        {
            var original = image.ReadSectorAsync(index).GetAwaiter().GetResult().Data.ToArray();
            data.CopyTo(original.AsSpan((int)(offset % image.SectorSize), C.SectorBytes));
            image.WriteSector(index, original);
        }
    }
}
