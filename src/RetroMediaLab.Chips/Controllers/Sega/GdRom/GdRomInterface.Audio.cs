using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.GdRom;

internal static unsafe partial class GdRomInterface
{
    private const int CddaSize = 2352 / 2;
    private static readonly short[] CddaSector = new short[CddaSize];
    private static uint _cddaIndex = CddaSize;

    internal static void InvalidateCddaSector() => _cddaIndex = CddaSize;

    internal static void ReadCddaSample(out int left, out int right)
    {
        left = right = 0;
        if (CddaNoInfo)
        {
            InvalidateCddaSector();
            return;
        }
        if (!CddaPlaying)
            return;
        if (_cddaIndex >= CddaSize)
        {
            _cddaIndex = 0;
            fixed (short* sector = CddaSector)
                ReadCddaSector(sector);
        }
        if (!CddaPlaying)
            return;
        left = CddaSector[_cddaIndex++];
        right = CddaSector[_cddaIndex++];
        if (_cddaIndex == CddaSize)
            CompleteCddaSector();
    }

    internal static void ResetAudioSamples()
    {
        Array.Clear(CddaSector);
        InvalidateCddaSector();
    }

    internal static void SerializeAudioSamples(BinaryWriter writer)
    {
        writer.Write(MemoryMarshal.AsBytes(CddaSector.AsSpan()));
        writer.Write(_cddaIndex);
    }

    internal static void DeserializeAudioSamples(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(CddaSector.AsSpan()));
        uint cddaIndex = reader.ReadUInt32();
        if (cddaIndex > CddaSize || (cddaIndex & 1) != 0)
            throw new InvalidDataException("Invalid GD-ROM CDDA sample index.");
        _cddaIndex = cddaIndex;
    }
}
