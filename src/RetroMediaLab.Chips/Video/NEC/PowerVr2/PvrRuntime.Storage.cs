using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

internal static partial class PvrRuntime
{
    private static string _systemDataDirectory = string.Empty;
    private static string _contentDirectory = string.Empty;

    internal static void ConfigureAssetStorage(string systemDataDirectory, string contentDirectory)
    {
        _systemDataDirectory = systemDataDirectory;
        _contentDirectory = contentDirectory;
    }

    internal static string GetShaderCachePath(string filename) => Sh4Platform.GetWritableDataPath(filename);

    internal static string GetTextureLoadPath(string gameId)
    {
        if (gameId.Length == 0)
            return string.Empty;

        foreach (string path in PvrConfiguration.TexturePaths)
        {
            string gameDirectory = Path.Combine(path, gameId);
            if (Directory.Exists(gameDirectory))
                return gameDirectory;

            string textureDirectory = Path.Combine(path, "textures", gameId);
            if (Directory.Exists(textureDirectory))
                return textureDirectory;
        }

        string relative = Path.Combine("textures", gameId);
        string writable = Sh4Platform.GetWritableDataPath(relative);
        if (Directory.Exists(writable))
            return writable;

        string? gameParent = Path.GetDirectoryName(Sh4DreamcastRuntime.Content.Path);
        foreach (string? directory in new[] { _systemDataDirectory, _contentDirectory, gameParent })
        {
            if (string.IsNullOrEmpty(directory))
                continue;

            string candidate = Path.Combine(directory, relative);
            if (Directory.Exists(candidate))
                return candidate;
        }

        return writable;
    }

    internal static string GetTextureDumpPath()
    {
        string directory = PvrConfiguration.TextureDumpPath.Length == 0
            ? Sh4Platform.GetWritableDataPath("texdump")
            : PvrConfiguration.TextureDumpPath;
        return Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
    }
}
