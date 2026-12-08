namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private static bool MatchBreakAddress(uint address, uint expected, uint mask, int size)
    {
        uint alignmentMask = size switch
        {
            1 => 0xffffffffu, 2 => 0xfffffffeu, 4 => 0xfffffffcu,
            _ => throw new ArgumentOutOfRangeException(nameof(size))
        };
        return ((address ^ expected) & ~mask & alignmentMask) == 0;
    }
    private static bool MatchExternalBreakAddress(uint address, uint expected, uint mask)
    {
        const uint PhysicalMask = 0x07ffffff;
        return (((address & PhysicalMask) ^ expected) & ~mask) == 0;
    }

}
