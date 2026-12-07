using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int _unit;

    private bool _selected;

    private IDiskSectors? _selectedImage;

    public int Unit => _unit;

    private static int CheckedUnit(int unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, C.UnitCount);
        return unit;
    }

    private static byte UnitBit(int unit) => (byte)(1 << (unit + C.UnitMaskFirstBit));

    private IDiskSectors? Image => _disk(_unit);
}
