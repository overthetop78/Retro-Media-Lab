namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts;

internal sealed record ControllerVisualDefinition(
    string ResourceKey,
    IReadOnlyList<string> VisualIds,
    IReadOnlyDictionary<EmulationControllerVisualControl, string> Commands);
