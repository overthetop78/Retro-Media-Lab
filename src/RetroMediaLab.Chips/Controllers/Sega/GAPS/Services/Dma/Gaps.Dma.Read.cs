using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void ReadDma(ulong address, Span<byte> destination) =>
        Ram.AsSpan((int)(address & GapsRamMask), destination.Length).CopyTo(destination);

}
