using System.IO;

namespace RetroMediaLab.Network.Protocols.Modem;
internal static class ModemContextFunctions
{
    internal const int Version = 1;
    internal const int MaximumCollectionLength = 1_048_576;
    internal const string InvalidContext = "Invalid modem protocol context.";
    internal static void Header(BinaryWriter writer) => writer.Write(Version);
    internal static void Header(BinaryReader reader)
    {
        if (reader.ReadInt32() != Version)
            throw new InvalidDataException(InvalidContext);
    }

    internal static int Count(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        if ((uint)count > MaximumCollectionLength)
            throw new InvalidDataException(InvalidContext);
        return count;
    }

    internal static void WriteBytes(BinaryWriter writer, IReadOnlyCollection<byte> values)
    {
        writer.Write(values.Count);
        foreach (byte value in values)
            writer.Write(value);
    }

    internal static byte[] ReadBytes(BinaryReader reader)
    {
        int count = Count(reader);
        byte[] bytes = new byte[count];
        reader.BaseStream.ReadExactly(bytes);
        return bytes;
    }
}
