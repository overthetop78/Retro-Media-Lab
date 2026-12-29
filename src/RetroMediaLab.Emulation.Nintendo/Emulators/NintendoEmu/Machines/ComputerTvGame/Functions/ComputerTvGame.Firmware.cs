using System.IO;
using System.Security.Cryptography;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Functions;

internal static class ComputerTvGameFirmware
{
    internal static async ValueTask<IReadOnlyList<EmulationFirmwareCandidate>> ScanFileAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var stream = File.OpenRead(path);
        if (stream.Length != 1024) return [];
        var digest = Convert.ToHexString(await SHA1.HashDataAsync(stream, cancellationToken));
        var candidates = new List<EmulationFirmwareCandidate>();
        for (var index = 0; index < Settings.RomFields.Length; index++)
        {
            var known = digest.Equals(Settings.RomSha1[index], StringComparison.OrdinalIgnoreCase);
            if (!known && !Path.GetFileName(path).Equals(Settings.RomNames[index], StringComparison.OrdinalIgnoreCase)) continue;
            candidates.Add(new(digest + Settings.RomFields[index], path, Settings.RomNames[index], null,
                known ? EmulationFirmwareCompatibility.PartiallyCompatible : EmulationFirmwareCompatibility.Unknown, Settings.RomFields[index])
                { ExplanationResourceKey = known ? Settings.ResourcePrefix + "ArcadeProgram" : null });
        }
        return candidates;
    }
}
