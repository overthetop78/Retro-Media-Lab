using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using SegaEmuFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastStorageException(string path, Exception? inner = null)
    : IOException(path, inner);

internal static class DreamcastHostStorage
{
    private static IReadOnlyDictionary<string, string> _firmwarePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static string _systemDirectory = "";
    private static string _contentDirectory = "";
    private static string _saveDirectory = "";

    internal static void Configure(string systemDirectory, string contentDirectory, string saveDirectory,
        IReadOnlyDictionary<string, string>? firmwarePaths = null)
    {
        _firmwarePaths = firmwarePaths ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _systemDirectory = systemDirectory;
        _contentDirectory = contentDirectory;
        _saveDirectory = saveDirectory;
        DreamcastBoard.Instance.Sh4.SetUserDataDirectory(saveDirectory);
        MapleMachine.ConfigureStorage(GetMapleArcadeFlashPath);
        if (DreamcastBoard.Instance.Holly is { } holly)
            BindGraphicsStorage(holly);
    }

    internal static void BindGraphicsStorage(HollyChip holly) =>
        holly.GraphicsConfigureAssetStorage(_systemDirectory, _contentDirectory);

    private const string VmuA1Suffix = "_vmu_save_A1.bin";
    internal static string VmuDirectory { get; set; } = string.Empty;
    internal static bool PerGameVmu { get; set; }

    private static string GetMapleArcadeFlashPath() =>
        DreamcastBoard.Instance.Sh4.GetWritableDataPath(DreamcastSettings.Content.FileName);

    internal static string GetVmuPath(string port, bool save)
    {
        string name = "vmu_save_" + port + ".bin";
        bool perGame = port == "A1" && PerGameVmu;
        if (perGame)
        {
            if (DreamcastBoard.Instance.Sh4.Platform.IsConsole && DreamcastSettings.Content.GameId.Length != 0)
            {
                const string invalidCharacters = " /\\:*?|<>\"";
                char[] gameId = DreamcastSettings.Content.GameId.ToCharArray();
                for (int index = 0; index < gameId.Length; index++)
                {
                    if (invalidCharacters.Contains(gameId[index]))
                        gameId[index] = '_';
                }
                name = new string(gameId) + VmuA1Suffix;
            }
            else if (DreamcastSettings.Content.Path.Length != 0)
                return GetMapleArcadeFlashPath() + VmuA1Suffix;
        }

        if (VmuDirectory.Length != 0)
        {
            string configured = Path.Combine(VmuDirectory, name);
            if (save || File.Exists(configured))
                return configured;
        }

        string writable = DreamcastBoard.Instance.Sh4.GetWritableDataPath(name);
        if (save || File.Exists(writable))
            return writable;

        string readable = Path.Combine(_contentDirectory, name);
        if (_contentDirectory.Length != 0 && File.Exists(readable))
            return readable;

        if (perGame && DreamcastSettings.Content.Path.Length != 0)
        {
            string legacy = GetMapleArcadeFlashPath() + VmuA1Suffix;
            if (File.Exists(legacy))
                return legacy;
        }

        string legacyConfig = Path.Combine(_systemDirectory, name);
        return _systemDirectory.Length != 0 && File.Exists(legacyConfig) ? legacyConfig : writable;
    }

    internal static (FileStream? File, string? PreviousPath) OpenVmu(string port, byte[] contents)
    {
        FileStream? file = null;
        string? previousPath = null;
        string readPath = GetVmuPath(port, false);
        bool readOpened = false;
        using (Stream? input = OpenVmuReadFile(readPath))
        {
            if (input is null)
            {
                Trace.TraceInformation($"Unable to open VMU file \"{readPath}\", creating new file");
            }
            else
            {
                readOpened = true;
                int count = 0;
                try
                {
                    count = input.ReadAtLeast(contents, contents.Length, false);
                }
                catch (IOException)
                {
                }
                if (count != contents.Length)
                    Trace.TraceWarning($"Failed to read the VMU file \"{readPath}\" from disk");
            }
        }
        string writePath = GetVmuPath(port, true);
        try
        {
            file = new FileStream(writePath, FileMode.Open, FileAccess.ReadWrite);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try
            {
                file = new FileStream(writePath, FileMode.Create, FileAccess.ReadWrite);
            }
            catch (Exception createError) when (createError is IOException or UnauthorizedAccessException)
            {
                Trace.TraceError($"Failed to create VMU save file \"{writePath}\"");
            }
            if (file is not null && readOpened)
                previousPath = readPath;
        }

        return (file, previousPath);
    }

    private static Stream? OpenVmuReadFile(string path)
    {
        try
        {
            return File.OpenRead(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static void RemoveVmuFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning(exception.Message);
        }
    }

    internal static FileInfo GetFileInfo(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.Exists)
                return file;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            throw new DreamcastStorageException(path, exception);
        }
        throw new DreamcastStorageException(path);
    }

    internal static string GetFileBasename(string path) => Path.GetFileNameWithoutExtension(path);

    internal static string GetFileExtension(string path)
    {
        string extension = Path.GetExtension(path);
        return extension.Length == 0 ? "" : extension[1..].ToLowerInvariant();
    }

    internal static string GetArcadeFlashPath() =>
        Path.Combine(_saveDirectory, DreamcastSettings.Content.FileName);

    internal static string GetFlashSavePath(string prefix, string name) =>
        Path.Combine(_saveDirectory, prefix + name);

    internal static string FindFlash(string prefix, string names)
    {
        int start = 0;
        while (start < names.Length)
        {
            int separator = names.IndexOf(';', start);
            string name = separator == -1 ? names[start..] : names[start..separator];
            int placeholder = name.IndexOf('%');
            if (placeholder != -1)
                name = name[..placeholder] + prefix + name[(placeholder + 1)..];

            string writablePath = GetFlashSavePath("", name);
            if (File.Exists(writablePath))
                return writablePath;

            string firmwareFile = name switch
            {
                "dc_boot.bin" or "dc_bios.bin" => SegaEmuFirmware.DreamcastBootRom,
                "dc_nvmem.bin" => SegaEmuFirmware.DreamcastFlashRom,
                _ when name == Path.GetFileName(SegaEmuFirmware.DreamcastFlashRom) => SegaEmuFirmware.DreamcastFlashRom,
                _ => name
            };
            if (firmwareFile.Length != 0)
            {
                string firmwarePath = _firmwarePaths.GetValueOrDefault(firmwareFile, string.Empty);
                if (File.Exists(firmwarePath))
                    return firmwarePath;
            }

            string? gameDirectory = Path.GetDirectoryName(DreamcastSettings.Content.Path);
            if (!string.IsNullOrEmpty(gameDirectory))
            {
                string gamePath = Path.Combine(gameDirectory, name);
                if (File.Exists(gamePath))
                    return gamePath;
            }
            string contentPath = Path.Combine(_contentDirectory, name);
            if (File.Exists(contentPath))
                return contentPath;

            if (separator == -1)
                break;
            start = separator + 1;
        }
        return "";
    }
}
