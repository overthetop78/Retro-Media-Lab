using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class DreamcastDescrambler
{
    private const int MaxChunk = 2 * 1024 * 1024;
    private static readonly int[] Indices = new int[MaxChunk / 32];
    private static uint _seed;

    private static void Seed(uint value) => _seed = value & 0xffff;

    private static uint Next()
    {
        _seed = (_seed * 2109 + 9273) & 0x7fff;
        return (_seed + 0xc000) & 0xffff;
    }

    private static void LoadChunk(ref ReadOnlySpan<byte> source, Span<byte> destination, int size)
    {
        Sh4HostRuntime.Verify(size <= MaxChunk);
        size /= 32;
        for (int i = 0; i < size; i++)
            Indices[i] = i;

        for (int i = size - 1; i >= 0; i--)
        {
            int replacement = (int)((Next() * (uint)i) >> 16);
            (Indices[i], Indices[replacement]) = (Indices[replacement], Indices[i]);
            source[..32].CopyTo(destination.Slice(32 * Indices[i], 32));
            source = source[32..];
        }
    }

    internal static partial void Descramble(ReadOnlySpan<byte> source, Span<byte> destination, uint size)
    {
        Seed(size);
        for (int chunkSize = MaxChunk; chunkSize >= 32; chunkSize >>= 1)
        {
            while (size >= chunkSize)
            {
                LoadChunk(ref source, destination, chunkSize);
                size -= (uint)chunkSize;
                destination = destination[chunkSize..];
            }
        }
        if (size != 0)
            source[..(int)size].CopyTo(destination);
    }
}
