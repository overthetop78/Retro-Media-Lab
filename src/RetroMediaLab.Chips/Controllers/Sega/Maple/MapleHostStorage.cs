using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static class MapleHostStorage
{
    private const string VmuA1Suffix = "_vmu_save_A1.bin";
    private static string _systemDirectory = string.Empty;
    private static string _contentDirectory = string.Empty;

    internal static string VmuDirectory { get; set; } = string.Empty;
    internal static bool PerGameVmu { get; set; }

    internal static void Configure(string systemDirectory, string contentDirectory)
    {
        _systemDirectory = systemDirectory;
        _contentDirectory = contentDirectory;
    }

    internal static string GetVmuPath(string port, bool save)
    {
        string name = "vmu_save_" + port + ".bin";
        bool perGame = port == "A1" && PerGameVmu;
        if (perGame)
        {
            if (MapleSettings.Platform.IsConsole && MapleSettings.Content.GameId.Length != 0)
            {
                const string invalidCharacters = " /\\:*?|<>\"";
                char[] gameId = MapleSettings.Content.GameId.ToCharArray();
                for (int index = 0; index < gameId.Length; index++)
                {
                    if (invalidCharacters.Contains(gameId[index]))
                        gameId[index] = '_';
                }
                name = new string(gameId) + VmuA1Suffix;
            }
            else if (MapleSettings.Content.Path.Length != 0)
                return GetArcadeFlashPath() + VmuA1Suffix;
        }

        if (VmuDirectory.Length != 0)
        {
            string configured = Path.Combine(VmuDirectory, name);
            if (save || File.Exists(configured))
                return configured;
        }

        string writable = Sh4Platform.GetWritableDataPath(name);
        if (save || File.Exists(writable))
            return writable;

        string readable = Path.Combine(_contentDirectory, name);
        if (_contentDirectory.Length != 0 && File.Exists(readable))
            return readable;

        if (perGame && MapleSettings.Content.Path.Length != 0)
        {
            string legacy = GetArcadeFlashPath() + VmuA1Suffix;
            if (File.Exists(legacy))
                return legacy;
        }

        string legacyConfig = Path.Combine(_systemDirectory, name);
        return _systemDirectory.Length != 0 && File.Exists(legacyConfig) ? legacyConfig : writable;
    }

    internal static string GetArcadeFlashPath() =>
        Sh4Platform.GetWritableDataPath(MapleSettings.Content.FileName);

    internal static Stream? OpenFile(string path, string mode)
    {
        if (mode != "rb")
            throw new ArgumentOutOfRangeException(nameof(mode));

        try
        {
            return File.OpenRead(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static void Remove(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning(exception.Message);
        }
    }
}
