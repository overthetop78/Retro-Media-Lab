using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void WriteDma(ulong address, ReadOnlySpan<byte> source) =>
        source.CopyTo(Ram.AsSpan((int)(address & GapsRamMask), source.Length));

}
