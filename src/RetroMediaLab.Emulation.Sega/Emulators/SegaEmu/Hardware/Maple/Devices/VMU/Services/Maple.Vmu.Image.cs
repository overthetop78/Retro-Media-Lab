using System.IO;
using System.IO.Compression;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleVmuImage
{
    internal static void Initialize(byte[] destination)
    {
        using var input = new MemoryStream(DefaultVmu, writable: false);
        using var compressed = new ZLibStream(input, CompressionMode.Decompress);
        compressed.ReadExactly(destination);
        if (compressed.ReadByte() != -1)
            throw new InvalidDataException(ErrorMessages.InvalidVmuDefaultImage());
    }
}
