using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed class PvrAssetStorage
{
    private readonly PvrGraphicsModule _module;
    internal PvrAssetStorage(PvrGraphicsModule module) => _module = module;

    private string _systemDataDirectory = string.Empty;
    private string _contentDirectory = string.Empty;

    internal void ConfigureAssetStorage(string systemDataDirectory, string contentDirectory)
    {
        _systemDataDirectory = systemDataDirectory;
        _contentDirectory = contentDirectory;
    }

    internal string GetShaderCachePath(string filename) => _module.HostInputs.WritableDataPath(filename);

    internal string GetTextureLoadPath(string gameId)
    {
        if (gameId.Length == 0)
            return string.Empty;

        foreach (string path in _module.TexturePaths)
        {
            string gameDirectory = Path.Combine(path, gameId);
            if (Directory.Exists(gameDirectory))
                return gameDirectory;

            string textureDirectory = Path.Combine(path, "textures", gameId);
            if (Directory.Exists(textureDirectory))
                return textureDirectory;
        }

        string relative = Path.Combine("textures", gameId);
        string writable = _module.HostInputs.WritableDataPath(relative);
        if (Directory.Exists(writable))
            return writable;

        string? gameParent = Path.GetDirectoryName(_module.HostInputs.ContentPath());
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

    internal string GetTextureDumpPath()
    {
        string directory = _module.TextureDumpPath.Length == 0
            ? _module.HostInputs.WritableDataPath("texdump")
            : _module.TextureDumpPath;
        return Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
    }
}
