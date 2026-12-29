using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Diagnostics;
using System.IO;
using SegaEmuFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastHostStorage
{
    private readonly DreamcastEmulator _owner;
    internal DreamcastHostStorage(DreamcastEmulator owner) => _owner = owner;
    private IReadOnlyDictionary<string, string> _firmwarePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private string _systemDirectory = "";
    private string _contentDirectory = "";
    private string _saveDirectory = "";

    internal void Configure(string systemDirectory, string contentDirectory, string saveDirectory,
        IReadOnlyDictionary<string, string>? firmwarePaths = null)
    {
        _firmwarePaths = firmwarePaths is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(firmwarePaths, StringComparer.OrdinalIgnoreCase);
        _systemDirectory = systemDirectory;
        _contentDirectory = contentDirectory;
        _saveDirectory = Path.GetFullPath(saveDirectory);
        _owner.Sh4.SetUserDataDirectory(saveDirectory);
        _owner.Maple.ConfigureStorage(GetMapleArcadeFlashPath);
        if (_owner.Holly is { } holly)
            BindGraphicsStorage(holly);
    }

    internal void BindGraphicsStorage(HollyChip holly) =>
        holly.GraphicsConfigureAssetStorage(_systemDirectory, _contentDirectory);

    internal string VmuDirectory { get; set; } = string.Empty;
    internal bool PerGameVmu { get; set; }

    private string GetMapleArcadeFlashPath() =>
        _owner.Sh4.GetWritableDataPath(_owner.Settings.Content.FileName);

    internal string GetVmuPath(string port, bool save)
    {
        string name = "vmu_save_" + port + ".bin";
        bool perGame = port == "A1" && PerGameVmu;
        if (perGame)
        {
            if (_owner.Sh4.Platform.IsConsole && _owner.Settings.Content.GameId.Length != 0)
            {
                const string invalidCharacters = " /\\:*?|<>\"";
                char[] gameId = _owner.Settings.Content.GameId.ToCharArray();
                for (int index = 0; index < gameId.Length; index++)
                {
                    if (invalidCharacters.Contains(gameId[index]))
                        gameId[index] = '_';
                }
                name = new string(gameId) + DreamcastStorageConstants.VmuA1Suffix;
            }
            else if (_owner.Settings.Content.Path.Length != 0)
                return GetMapleArcadeFlashPath() + DreamcastStorageConstants.VmuA1Suffix;
        }

        if (VmuDirectory.Length != 0)
        {
            string configured = Path.Combine(VmuDirectory, name);
            if (save || File.Exists(configured))
                return configured;
        }

        string writable = _owner.Sh4.GetWritableDataPath(name);
        if (save || File.Exists(writable))
            return writable;

        string readable = Path.Combine(_contentDirectory, name);
        if (_contentDirectory.Length != 0 && File.Exists(readable))
            return readable;

        if (perGame && _owner.Settings.Content.Path.Length != 0)
        {
            string legacy = GetMapleArcadeFlashPath() + DreamcastStorageConstants.VmuA1Suffix;
            if (File.Exists(legacy))
                return legacy;
        }

        string legacyConfig = Path.Combine(_systemDirectory, name);
        return _systemDirectory.Length != 0 && File.Exists(legacyConfig) ? legacyConfig : writable;
    }

    internal (FileStream? File, string? PreviousPath) OpenVmu(string port, byte[] contents)
    {
        FileStream? file = null;
        string? previousPath = null;
        string readPath = GetVmuPath(port, false);
        bool readComplete = false;
        using (Stream? input = OpenVmuReadFile(readPath))
        {
            if (input is null)
            {
                Trace.TraceInformation(ErrorMessages.VmuFileMissing(readPath));
            }
            else
            {
                int count = 0;
                try
                {
                    count = input.ReadAtLeast(contents, contents.Length, false);
                    readComplete = count == contents.Length;
                }
                catch (IOException)
                {
                }
                if (count != contents.Length)
                    Trace.TraceWarning(ErrorMessages.VmuReadFailed(readPath));
            }
        }
        string writePath = GetVmuPath(port, true);
        bool opened = false;
        try
        {
            file = new FileStream(writePath, FileMode.OpenOrCreate, FileAccess.ReadWrite);
            if (readComplete && file.Length == 0)
                previousPath = readPath;
            opened = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError(ErrorMessages.VmuCreateFailed(writePath));
        }
        finally
        {
            if (!opened)
            {
                try { file?.Dispose(); }
                finally { file = null; }
            }
        }

        return (file, previousPath);
    }

    private Stream? OpenVmuReadFile(string path)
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

    internal void RemoveVmuFile(string path)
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

    internal FileInfo GetFileInfo(string path)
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


    internal string GetFileExtension(string path)
    {
        string extension = Path.GetExtension(path);
        return extension.Length == 0 ? "" : extension[1..].ToLowerInvariant();
    }


    internal string GetFlashSavePath(string prefix, string name) =>
        Path.IsPathFullyQualified(_saveDirectory)
            ? Path.Combine(_saveDirectory, prefix + name)
            : throw new DreamcastStorageException(_saveDirectory);

    internal string FindFlash(string prefix, string names)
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
            if (File.Exists(writablePath)
                && (name != DreamcastNvMemory.SystemSettingsFileName
                    || new FileInfo(writablePath).Length == _owner.Sh4.Platform.FlashSize))
                return writablePath;

            string firmwareFile = name switch
            {
                "dc_boot.bin" or "dc_bios.bin" => SegaEmuFirmware.DreamcastBootRom,
                DreamcastNvMemory.SystemSettingsFileName => SegaEmuFirmware.DreamcastFlashRom,
                _ when name == Path.GetFileName(SegaEmuFirmware.DreamcastFlashRom) => SegaEmuFirmware.DreamcastFlashRom,
                _ => name
            };
            if (firmwareFile.Length != 0)
            {
                string firmwarePath = _firmwarePaths.GetValueOrDefault(firmwareFile, string.Empty);
                if (File.Exists(firmwarePath))
                    return firmwarePath;
            }

            string? gameDirectory = Path.GetDirectoryName(_owner.Settings.Content.Path);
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
