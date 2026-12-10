namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    // PCI DMA boundary wrapping is an emulation hypothesis; see Bba.Lot2.9c55dac94.md.
    public void ReadDma(ulong address, Span<byte> destination)
    {
        int offset = (int)(address & GapsRamMask);
        int available = GapsRamSize - offset;
        if (destination.Length <= available)
        {
            Ram.AsSpan(offset, destination.Length).CopyTo(destination);
            return;
        }

        while (!destination.IsEmpty)
        {
            int length = Math.Min(destination.Length, available);
            Ram.AsSpan(offset, length).CopyTo(destination);
            destination = destination[length..];
            offset = 0;
            available = GapsRamSize;
        }
    }
}
