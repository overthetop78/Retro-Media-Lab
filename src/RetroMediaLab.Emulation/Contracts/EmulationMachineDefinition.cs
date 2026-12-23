using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.Emulation.Contracts;

/// <summary>Machine et chemin d’image externe relatif au dossier de l’application.</summary>
public sealed record EmulationMachineDefinition(string Id, string DisplayResourceKey, string? ImagePath = null)
{
    /// <summary>Dossiers propres à cette machine, relatifs à son dossier. Le SDK assure leur création.</summary>
    public IReadOnlyList<string> Directories { get; init; } = [EmulationPathConstants.FirmwareDirectoryName];
}
