namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts;

/// <summary>Commandes et présentation du panneau intégré d'une machine Nintendo.</summary>
internal sealed record NativeInputPanel(
    int OptionsGroup,
    Func<MachineConfiguration, MachineConfiguration> Prepare,
    Func<int, IReadOnlyList<InputBindingDefinition>> Definitions,
    Func<int, string> TabName,
    Func<int, string> VisualId);
