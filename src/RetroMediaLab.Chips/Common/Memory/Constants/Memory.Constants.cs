namespace RetroMediaLab.Chips.Common.Memory;

internal static class ChipMemoryConstants
{
    internal const int BurstBytes = 32;
    internal const int WordBits = sizeof(ushort) * 8;
    internal const uint WordSwappedByteMask = sizeof(ushort) - 1;
}
