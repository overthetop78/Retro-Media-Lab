using System.IO;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Functions;

/// <summary>Inspecte les firmwares partagés de la marque et ceux de la machine, sans parcourir leurs médias ni leurs cores.</summary>
public static class EmulationFirmwareScanFunctions
{
    public static async ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanAsync(
        string moduleDirectory, string machineId,
        Func<string, CancellationToken, ValueTask<IReadOnlyList<EmulationFirmwareCandidate>>> inspect,
        CancellationToken cancellationToken = default)
    {
        var candidates = new List<EmulationFirmwareCandidate>();
        foreach (string directory in new[]
                 {
                     EmulationStoragePathFunctions.FirmwareDirectory(moduleDirectory),
                     EmulationStoragePathFunctions.FirmwareDirectory(EmulationStoragePathFunctions.MachineDirectory(moduleDirectory, machineId))
                 })
        {
            if (!Directory.Exists(directory)) continue;
            foreach (string file in Directory.EnumerateFiles(directory).Order(StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                candidates.AddRange(await inspect(file, cancellationToken).ConfigureAwait(false));
            }
        }
        return candidates;
    }
}
