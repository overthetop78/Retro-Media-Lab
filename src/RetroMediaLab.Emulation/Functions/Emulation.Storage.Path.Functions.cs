using System.IO;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Functions;

/// <summary>Chemins des modules et de leurs configurations sous la racine fournie par l’hôte.</summary>
public static class EmulationStoragePathFunctions
{
    /// <summary>Prépare le dossier demandé et ses parents, sans déplacer de fichiers.</summary>
    public static string EnsureDirectory(string directory) => Directory.CreateDirectory(directory).FullName;

    /// <summary>Prépare la marque et ses firmwares partagés, sans créer les dossiers des machines.</summary>
    public static string CreateFirmwareDirectory(string directory) =>
        EnsureDirectory(FirmwareDirectory(directory));

    /// <summary>Prépare les dossiers d’une machine enregistrée, sans déplacer ni modifier les fichiers existants.</summary>
    public static void CreateMachineDirectory(string moduleDirectory, EmulationMachineDefinition machine)
    {
        string root = Path.GetFullPath(MachineDirectory(moduleDirectory, machine.Id));
        string boundary = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string[] directories = machine.Directories.Select(directory =>
        {
            string path = Path.GetFullPath(Path.Combine(root, directory));
            if (Path.IsPathRooted(directory) || !path.StartsWith(boundary, comparison))
                throw new ArgumentException(nameof(machine.Directories));
            return path;
        }).ToArray();
        EnsureDirectory(ConfigurationsDirectory(moduleDirectory, machine.Id));
        foreach (string directory in directories) EnsureDirectory(directory);
    }

    public static string FirmwareDirectory(string directory) =>
        Path.Combine(directory, EmulationPathConstants.FirmwareDirectoryName);

    public static string ModuleDirectory(string dataDirectory, string moduleId) =>
        Path.Combine(dataDirectory, EmulationPathConstants.RootDirectoryName,
            EmulationPathConstants.MachinesDirectoryName, moduleId);

    public static string MachineDirectory(string moduleDirectory, string machineId) =>
        Path.Combine(moduleDirectory, machineId);

    public static string ConfigurationsDirectory(string moduleDirectory) =>
        Path.Combine(moduleDirectory, EmulationPathConstants.ConfigurationsDirectoryName);

    public static string ConfigurationDirectory(string configurationsDirectory, Guid configurationId) =>
        Path.Combine(configurationsDirectory, configurationId.ToString("N"));

    public static string ConfigurationsDirectory(string moduleDirectory, string machineId) =>
        ConfigurationsDirectory(MachineDirectory(moduleDirectory, machineId));

    public static string ConfigurationDirectory(string moduleDirectory, string machineId, Guid configurationId) =>
        ConfigurationDirectory(ConfigurationsDirectory(moduleDirectory, machineId), configurationId);

    public static string StatesDirectory(string moduleDirectory, string machineId, Guid configurationId) =>
        Path.Combine(ConfigurationDirectory(moduleDirectory, machineId, configurationId), EmulationPathConstants.StatesDirectoryName);

    public static string CapturesDirectory(string picturesDirectory, string moduleId, string machineId) =>
        Path.Combine(picturesDirectory, "Retro Media Lab", moduleId, machineId);

    public static string SessionsDirectory(string moduleDirectory, string machineId, Guid configurationId) =>
        Path.Combine(ConfigurationDirectory(moduleDirectory, machineId, configurationId), EmulationPathConstants.SessionsDirectoryName);

    public static string ConvertedDirectory(string moduleDirectory, string machineId) =>
        Path.Combine(MachineDirectory(moduleDirectory, machineId), EmulationPathConstants.ConvertedDirectoryName);

    public static IEnumerable<string> ConfigurationFiles(string moduleDirectory, string fileName = EmulationPathConstants.ConfigurationFileName)
    {
        if (!Directory.Exists(moduleDirectory)) yield break;
        foreach (var directory in Directory.EnumerateDirectories(moduleDirectory).Order(StringComparer.OrdinalIgnoreCase))
        {
            string direct = Path.Combine(directory, fileName);
            if (File.Exists(direct)) yield return direct;
            string configurations = Path.GetFileName(directory) == EmulationPathConstants.ConfigurationsDirectoryName
                ? directory : ConfigurationsDirectory(directory);
            if (!Directory.Exists(configurations)) continue;
            foreach (var child in Directory.EnumerateDirectories(configurations).Order(StringComparer.OrdinalIgnoreCase))
            {
                string path = Path.Combine(child, fileName);
                if (File.Exists(path)) yield return path;
            }
        }
    }

    public static string? FindConfigurationFile(string moduleDirectory, Guid configurationId) =>
        ConfigurationFiles(moduleDirectory).FirstOrDefault(path =>
            Path.GetFileName(Path.GetDirectoryName(path)) == configurationId.ToString("N"));
}
