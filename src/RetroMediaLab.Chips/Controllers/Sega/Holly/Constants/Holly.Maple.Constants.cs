namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class HollyMapleDma
{
    internal const int MaximumDmaReplyCount = (1 << 26) / (3 * sizeof(uint));
    internal const int MaximumDmaReplyWords = MaximumDmaReplyCount * DmaOutputWordCount;
    private const int DmaOutputWordCount = RetroMediaLab.Chips.Controllers.Sega.Maple.MapleBusConstants.DmaOutputWordCount;
    private const int InputFrameBytes = 1024;
    private const uint DescriptorHeaderWords = 2;
    private const ulong InputBytesPerSecond = 2_000_000 / 8;
    private const ulong OutputBytesPerSecond = 740_000 / 8;
}
