namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private const uint GapsBridge = 0x001400;
    private const int GapsBridgeSize = 0x200;
    private const uint GapsPciConfig = 0x001600;
    private const int GapsPciConfigSize = 0x100;
    private const uint GapsRtlRegisters = 0x001700;
    private const int GapsRtlRegistersSize = 0x100;
    private const uint GapsInterruptEnable = 0x14;
    private const uint GapsReset = 0x18;
}
