using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteDma(
        ulong address,
        ReadOnlySpan<byte> source)
    {
        int offset = (int)(address & GapsRamMask);

        if (source.Length <= GapsRamSize - offset)
        {
            source.CopyTo(
                Ram.AsSpan(offset, source.Length));

            return;
        }

        WriteDmaWrapped(offset, source);
    }

    // PCI DMA boundary wrapping remains an emulation hypothesis; see Bba.Lot2.9c55dac94.md.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void WriteDmaWrapped(
        int offset,
        ReadOnlySpan<byte> source)
    {
        while (!source.IsEmpty)
        {
            int length = Math.Min(
                source.Length,
                GapsRamSize - offset);

            source[..length].CopyTo(
                Ram.AsSpan(offset, length));

            source = source[length..];
            offset = 0;
        }
    }
}
