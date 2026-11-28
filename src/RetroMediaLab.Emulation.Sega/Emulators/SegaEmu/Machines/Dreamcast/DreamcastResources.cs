using System.Diagnostics;
using System.IO;
using System.IO.Compression;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastResources
{
    private const string ResourceRoot = "RetroMediaLab.Emulation.Sega.Dreamcast.";

    internal static byte[]? Load(string path)
    {
        var assembly = typeof(DreamcastResources).Assembly;
        string name = ResourceRoot + path.Replace('/', '.');
        try
        {
            using Stream? compressed = assembly.GetManifestResourceStream(name + ".zip");
            if (compressed is not null)
            {
                using var archive = new ZipArchive(compressed, ZipArchiveMode.Read, leaveOpen: true);
                ZipArchiveEntry? entry = archive.Entries.FirstOrDefault();
                if (entry is not null)
                {
                    using Stream input = entry.Open();
                    using var output = new MemoryStream(checked((int)entry.Length));
                    input.CopyTo(output);
                    return output.ToArray();
                }
            }
            else
            {
                using Stream? input = assembly.GetManifestResourceStream(name);
                if (input is not null)
                {
                    using var output = new MemoryStream(checked((int)input.Length));
                    input.CopyTo(output);
                    return output.ToArray();
                }
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException)
        {
        }
        Trace.TraceInformation($"Resource not found: {path}");
        return null;
    }
}
