using System.IO;

namespace RetroMediaLab.App.Services.Storage;

internal static class BlankMediaFile
{
    internal static void Create(string path, long size, Action<Stream>? initialize = null, bool overwrite = false)
    {
        var created = false;
        var finished = false;
        var target = Path.GetFullPath(path);
        var output = overwrite ? target + "." + Guid.NewGuid().ToString("N") + ".creating" : target;
        try
        {
            StoragePaths.EnsureDirectory(Path.GetDirectoryName(target)!);
            using (var image = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                image.SetLength(size);
                initialize?.Invoke(image);
                image.Flush(flushToDisk: true);
            }
            if (overwrite) File.Move(output, target, overwrite: true);
            finished = true;
        }
        finally
        {
            if (created && !finished && File.Exists(output)) File.Delete(output);
        }
    }
}
