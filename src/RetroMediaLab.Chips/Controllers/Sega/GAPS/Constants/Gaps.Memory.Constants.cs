namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private const uint GapsRamBase = 0x840000;
    private const uint GapsRamBaseMask = 0xff0000;
    private const int GapsRamSize = 0x8000;
    private const uint GapsRamMask = GapsRamSize - 1;
    private const uint GapsDmaOffset = 0x2c;
    internal const uint GapsDmaBase = 0x28;
}
