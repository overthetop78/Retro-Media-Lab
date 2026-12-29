using System.IO;
using System.Security.Cryptography;
using System.Text;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.State;

/// <summary>Enveloppe interne des boards natives ; le SDK fournit le fichier .rmlstate et ses métadonnées.</summary>
internal static class NintendoMachineState
{
    internal static byte[] Capture(string identity, Action<BinaryWriter> write)
    {
        using var payload = new MemoryStream(); using (var writer = new BinaryWriter(payload, Encoding.UTF8, true)) write(writer);
        var data = payload.ToArray();
        using var stream = new MemoryStream(); using var output = new BinaryWriter(stream);
        output.Write(1); output.Write(Encoding.UTF8.GetBytes(identity));
        output.Write(SHA256.HashData(data)); output.Write(data); return stream.ToArray();
    }
    internal static BinaryReader Open(ReadOnlySpan<byte> data, string identity)
    {
        var name = Encoding.UTF8.GetBytes(identity);
        var headerLength = sizeof(int) + name.Length + SHA256.HashSizeInBytes;
        if (data.Length < headerLength || System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(data) != 1 ||
            !data.Slice(sizeof(int), name.Length).SequenceEqual(name) ||
            !data.Slice(sizeof(int) + name.Length, SHA256.HashSizeInBytes).SequenceEqual(SHA256.HashData(data[headerLength..]))) throw new InvalidDataException();
        return new BinaryReader(new MemoryStream(data[headerLength..].ToArray(), false));
    }
    internal static void End(BinaryReader reader)
    {
        if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException();
    }
    internal static void WriteBlob(BinaryWriter writer, ReadOnlySpan<byte> data) { writer.Write(data.Length); writer.Write(data); }
    internal static byte[] ReadBlob(BinaryReader reader)
    {
        var length = reader.ReadInt32();
        if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position) throw new InvalidDataException();
        var data = reader.ReadBytes(length); if (data.Length != length) throw new EndOfStreamException(); return data;
    }
    internal static void WriteOptions(BinaryWriter writer, IReadOnlyDictionary<string, string> options)
    {
        writer.Write(options.Count);
        foreach (var item in options.OrderBy(item => item.Key, StringComparer.Ordinal)) { writer.Write(item.Key); writer.Write(item.Value); }
    }
    internal static Dictionary<string, string> ReadOptions(BinaryReader reader, IReadOnlyDictionary<string, string> defaults)
    {
        var count = reader.ReadInt32(); if (count != defaults.Count) throw new InvalidDataException();
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < count; index++)
        {
            var key = reader.ReadString(); var value = reader.ReadString();
            if (!defaults.ContainsKey(key) || !result.TryAdd(key, value)) throw new InvalidDataException();
        }
        return result;
    }
}
