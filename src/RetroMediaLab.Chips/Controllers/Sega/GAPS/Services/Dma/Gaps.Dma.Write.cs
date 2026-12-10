namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    // PCI DMA boundary wrapping is an emulation hypothesis; see Bba.Lot2.9c55dac94.md.
    public void WriteDma(ulong address, ReadOnlySpan<byte> source)
    {
        int offset = (int)(address & GapsRamMask);
        int available = GapsRamSize - offset;
        if (source.Length <= available)
        {
            source.CopyTo(Ram.AsSpan(offset, source.Length));
            return;
        }

        while (!source.IsEmpty)
        {
            int length = Math.Min(source.Length, available);
            source[..length].CopyTo(Ram.AsSpan(offset, length));
            source = source[length..];
            offset = 0;
            available = GapsRamSize;
        }
    }
}
