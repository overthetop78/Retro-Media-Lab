namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class DreamcastDescrambler
{
    internal static partial void Descramble(ReadOnlySpan<byte> source, Span<byte> destination, uint size);
}
