namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool MatchBreakData(uint data, uint expected, uint mask, int size)
    {
        uint widthMask = size switch
        {
            1 => 0xffu, 2 => 0xffffu, 4 => 0xffffffffu,
            _ => throw new ArgumentOutOfRangeException(nameof(size))
        };
        return ((data ^ expected) & ~mask & widthMask) == 0;
    }
}
