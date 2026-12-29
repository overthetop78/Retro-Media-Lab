using System.IO;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

/// <summary>Générateur privé du modèle, avec état sauvegardable.</summary>
internal sealed partial class M5881xRandom
{
    internal void Write(BinaryWriter writer)
    {
        writer.Write(_next); writer.Write(_nextPrevious);
        foreach (var value in _seed) writer.Write(value);
    }

    internal static M5881xRandom Read(BinaryReader reader)
    {
        var result = new M5881xRandom(0) { _next = reader.ReadInt32(), _nextPrevious = reader.ReadInt32() };
        if (result._next is < 0 or >= StateSize || result._nextPrevious is < 0 or >= StateSize)
            throw new InvalidDataException();
        for (var index = 0; index < StateSize; index++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || value == Modulus) throw new InvalidDataException();
            result._seed[index] = value;
        }
        return result;
    }
}
