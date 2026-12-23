using RetroMediaLab.Emulation;
using RetroMediaLab.Infrastructure.Settings.Emulation;

namespace RetroMediaLab.App.Contracts.Emulation.Firmware;

/// <summary>Données du sélecteur commun ; la marque et le rôle restent définis par l'appelant.</summary>
internal sealed record EmulationFirmwareSettingsContent(
    string Destination,
    string CurrentPath,
    Func<CancellationToken, Task<IReadOnlyList<EmulationFirmwareCandidate>>> Refresh,
    Func<Task> OpenFolder,
    Func<EmulationFirmwareCandidate, bool> CanUse,
    Action<Exception> ShowError,
    Func<EmulationFirmwareCandidate, string> DestinationLabel,
    Func<EmulationFirmwareCandidate, string>? Explanation = null,
    string? BrandDirectory = null,
    string? MachineDirectory = null,
    Func<Task>? OpenBrandFolder = null,
    EmulationFirmwareSource Source = EmulationFirmwareSource.Machine,
    Func<EmulationFirmwareSource, Task>? SaveSource = null);
