#if PICO_SUPPORT_CYASSL || PICO_SUPPORT_POLARSSL
using System.Security.Cryptography;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static partial class PicoMd5
{
#if PICO_SUPPORT_CYASSL
    internal static partial void Sum(Span<byte> destination, ReadOnlySpan<byte> source)
    {
        using IncrementalHash md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        md5.AppendData(source);
        md5.GetHashAndReset(destination);
    }
#elif PICO_SUPPORT_POLARSSL
    internal static partial void Sum(Span<byte> destination, ReadOnlySpan<byte> source)
    {
        MD5.HashData(source, destination);
    }
#else
    private static PicoMd5Callback? _sum;

    internal static partial void Sum(Span<byte> destination, ReadOnlySpan<byte> source)
    {
        _sum?.Invoke(destination, source);
    }

    internal static partial void Register(PicoMd5Callback? callback)
    {
        _sum = callback;
    }
#endif
}
