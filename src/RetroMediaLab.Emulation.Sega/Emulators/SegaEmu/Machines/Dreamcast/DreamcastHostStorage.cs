using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using SegaEmuFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastStorageException(string path, Exception? inner = null)
    : IOException(path, inner);

internal static class DreamcastHostStorage
{
    private static string _systemDirectory = "";
    private static string _contentDirectory = "";
    private static string _saveDirectory = "";

    internal static void Configure(string systemDirectory, string contentDirectory, string saveDirectory)
    {
        _systemDirectory = systemDirectory;
        _contentDirectory = contentDirectory;
        _saveDirectory = saveDirectory;
        Sh4Machine.SetUserDataDirectory(saveDirectory);
        MapleMachine.ConfigureStorage(systemDirectory, contentDirectory);
        PvrMachineLink.ConfigureAssetStorage(systemDirectory, contentDirectory);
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

            string systemPath = Path.Combine(_systemDirectory, name);
            if (File.Exists(systemPath))
                return systemPath;

            string writablePath = GetFlashSavePath("", name);
            if (File.Exists(writablePath))
                return writablePath;

            string firmwareFile = name switch
            {
                "dc_boot.bin" or "dc_bios.bin" => SegaEmuFirmware.DreamcastBootRom,
                "dc_nvmem.bin" => SegaEmuFirmware.DreamcastFlashRom,
                _ => ""
            };
            if (firmwareFile.Length != 0)
            {
                string firmwarePath = Path.Combine(_systemDirectory, firmwareFile);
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
