using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static partial class PvrRuntime
{
    private static string _systemDataDirectory = string.Empty;
    private static string _contentDirectory = string.Empty;

    internal static void ConfigureAssetStorage(string systemDataDirectory, string contentDirectory)
    {
        _systemDataDirectory = systemDataDirectory;
        _contentDirectory = contentDirectory;
    }

    internal static string GetShaderCachePath(string filename) => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.WritableDataPath(filename);

    internal static string GetTextureLoadPath(string gameId)
    {
        if (gameId.Length == 0)
            return string.Empty;

        foreach (string path in HollyChip.GraphicsTexturePaths)
        {
            string gameDirectory = Path.Combine(path, gameId);
            if (Directory.Exists(gameDirectory))
                return gameDirectory;

            string textureDirectory = Path.Combine(path, "textures", gameId);
            if (Directory.Exists(textureDirectory))
                return textureDirectory;
        }

        string relative = Path.Combine("textures", gameId);
        string writable = global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.WritableDataPath(relative);
        if (Directory.Exists(writable))
            return writable;

        string? gameParent = Path.GetDirectoryName(global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.ContentPath());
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
        string directory = HollyChip.GraphicsTextureDumpPath.Length == 0
            ? global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsHostInputs.WritableDataPath("texdump")
            : HollyChip.GraphicsTextureDumpPath;
        return Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
    }
}
