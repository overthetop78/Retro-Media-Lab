using System.IO;
using System.IO.Compression;
using System.Text;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;

/// <summary>Charge les tables vectorielles internes, sans média LCD interchangeable.</summary>
internal static class GameAndWatchLcdTables
{
    internal static GameAndWatchLcdPath[] Load(string resource)
    {
        using var source = typeof(GameAndWatchLcdTables).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidDataException(resource);
        using var data = new DeflateStream(source, CompressionMode.Decompress);
        using var reader = new BinaryReader(data, Encoding.UTF8, leaveOpen: true);
        if (reader.ReadUInt32() != 0x3144434c) throw new InvalidDataException(resource);
        var count = reader.ReadInt32();
        if (count < 0) throw new InvalidDataException(resource);
        var paths = new GameAndWatchLcdPath[count];
        for (var index = 0; index < count; index++)
            paths[index] = new(reader.ReadString(), reader.ReadString(), reader.ReadUInt32());
        if (data.ReadByte() != -1) throw new InvalidDataException(resource);
        return paths;
    }
}
