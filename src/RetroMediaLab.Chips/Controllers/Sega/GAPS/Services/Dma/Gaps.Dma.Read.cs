using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ReadDma(
        ulong address,
        Span<byte> destination)
    {
        int offset = (int)(address & GapsRamMask);

        if (destination.Length <= GapsRamSize - offset)
        {
            Ram.AsSpan(offset, destination.Length)
                .CopyTo(destination);

            return;
        }

        ReadDmaWrapped(offset, destination);
    }

    // PCI DMA boundary wrapping remains an emulation hypothesis; see Bba.Lot2.9c55dac94.md.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ReadDmaWrapped(
        int offset,
        Span<byte> destination)
    {
        while (!destination.IsEmpty)
        {
            int length = Math.Min(
                destination.Length,
                GapsRamSize - offset);

            Ram.AsSpan(offset, length).CopyTo(destination);

            destination = destination[length..];
            offset = 0;
        }
    }
}
