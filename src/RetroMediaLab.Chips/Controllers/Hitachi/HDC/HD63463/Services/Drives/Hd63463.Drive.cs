using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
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
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(unit, Hd63463Constants.UnitCount);
        return unit;
    }

    private static byte UnitBit(int unit) => (byte)(1 << (unit + Hd63463Constants.UnitMaskFirstBit));

    private IDiskSectors? Image => _disk(_unit);
}
