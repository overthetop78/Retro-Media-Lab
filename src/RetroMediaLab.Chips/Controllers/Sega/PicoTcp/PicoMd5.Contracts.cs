namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal delegate void PicoMd5Callback(Span<byte> destination, ReadOnlySpan<byte> source);

internal static partial class PicoMd5
{
    internal static partial void Sum(Span<byte> destination, ReadOnlySpan<byte> source);

#if !PICO_SUPPORT_CYASSL && !PICO_SUPPORT_POLARSSL
    internal static partial void Register(PicoMd5Callback? callback);
#endif
}
