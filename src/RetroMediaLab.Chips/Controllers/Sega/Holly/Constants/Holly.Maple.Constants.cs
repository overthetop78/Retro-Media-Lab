namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class HollyMapleDma
{
    internal const int MaximumDmaReplyCount = (1 << 26) / (3 * sizeof(uint));
    internal const int MaximumDmaReplyWords = MaximumDmaReplyCount * DmaOutputWordCount;
    private const int DmaOutputWordCount = MapleInterface.DmaOutputWordCount;
}
