using RetroMediaLab.App.Services.Windows;
using RetroMediaLab.App.Constants.Storage;
using RetroMediaLab.Infrastructure.Settings;
using RetroMediaLab.Emulation.Functions;
using System.IO;

namespace RetroMediaLab.App.Services.Storage;

public static class StoragePaths
{
    private static string? _configuredEmulationStorageDirectory;
    public static bool IsPortable => File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag"));
    public static string DataDirectory { get; } = ResolveDataDirectory(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    public static string LogsDirectory => LogsDirectoryFor(DataDirectory);
    internal static string LogsDirectoryFor(string dataDirectory) => Path.Combine(dataDirectory, "Logs");
    internal static ISettingsStore OpenSettingsStore(string dataDirectory) =>
        new JsonSettingsStore(Path.Combine(dataDirectory, "settings.json"));
    public static string EmulationDirectory => Path.Combine(DataDirectory, "Emulation");
    public static string FirmwareCatalogDirectory => Path.Combine(EmulationDirectory, "Catalogs", "Firmware");
    public static string FirmwareCatalogPath(string platform) => Path.Combine(FirmwareCatalogDirectory, $"{platform.ToLowerInvariant()}.json");
    public static string EmulationStorageDirectory => string.IsNullOrWhiteSpace(_configuredEmulationStorageDirectory) ? Path.Combine(DataDirectory, "Emulation", "Storage") : Path.GetFullPath(_configuredEmulationStorageDirectory);

    public static void ConfigureEmulationStorageDirectory(string? directory) => _configuredEmulationStorageDirectory = string.IsNullOrWhiteSpace(directory) ? null : directory.Trim();
    internal static void ConfigureEmulationDirectories(AppSettings settings)
    {
        ConfigureEmulationStorageDirectory(settings.EmulationStorageFolder);
    }
    public static string HostToolsDirectory => Path.Combine(DataDirectory, "Greaseweazle");

    public static string? NormalizeHostToolsPath(string? path) => path;

    public static string ResolveDataDirectory(string roamingDirectory) =>
        Path.Combine(roamingDirectory, StoragePathConstants.ProductDirectory);

    internal static string EmulationModuleDirectory(string moduleId, string machineId, EmulationDefaultFolderCategory? category, string? firmwareDirectory = null, Guid? configurationId = null)
    {
        var moduleFolder = moduleId.Length == 0 ? moduleId : char.ToUpperInvariant(moduleId[0]) + moduleId[1..];
        var moduleDirectory = EmulationStoragePathFunctions.ModuleDirectory(DataDirectory, moduleId);
        var machineDirectory = EmulationStoragePathFunctions.MachineDirectory(moduleDirectory, machineId);
        return category switch
        {
            EmulationDefaultFolderCategory.Floppy => Path.Combine(EmulationStorageDirectory, StoragePathConstants.FloppiesDirectory, moduleFolder),
            EmulationDefaultFolderCategory.CompactDisc => Path.Combine(EmulationStorageDirectory, StoragePathConstants.CompactDiscsDirectory, moduleFolder),
            EmulationDefaultFolderCategory.HardDisk => Path.Combine(machineDirectory, StoragePathConstants.HardDisksDirectory),
            EmulationDefaultFolderCategory.Cartridge => Path.Combine(EmulationStorageDirectory, StoragePathConstants.CartridgesDirectory, moduleFolder),
            EmulationDefaultFolderCategory.Tape => Path.Combine(EmulationStorageDirectory, StoragePathConstants.TapesDirectory, moduleFolder),
            EmulationDefaultFolderCategory.State => EmulationStoragePathFunctions.StatesDirectory(moduleDirectory, machineId, configurationId ?? throw new ArgumentNullException(nameof(configurationId))),
            EmulationDefaultFolderCategory.Capture => MachineCaptureDirectory(moduleId, machineId),
            EmulationDefaultFolderCategory.Cheats => Path.Combine(machineDirectory, "Cheats"),
            EmulationDefaultFolderCategory.Firmware => firmwareDirectory
                ?? EmulationStoragePathFunctions.FirmwareDirectory(machineDirectory),
            _ => EmulationStorageDirectory
        };
    }

    internal static string MachineCaptureDirectory(string moduleId, string machineId) =>
        EmulationStoragePathFunctions.CapturesDirectory(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), moduleId, machineId);

    internal static void OpenDirectoryInExplorer(string directory)
    {
        EnsureDirectory(directory);
        ShellOpenService.Open(directory);
    }

    internal static void EnsureDirectory(string directory) => EmulationStoragePathFunctions.EnsureDirectory(directory);

    internal static string PrepareMemoryCardDirectory(string path)
    {
        var directory = Path.GetFullPath(path);
        EnsureDirectory(directory);
        return directory;
    }
}
