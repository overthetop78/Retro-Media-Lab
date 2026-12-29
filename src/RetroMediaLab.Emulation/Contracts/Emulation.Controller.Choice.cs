using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Functions;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationControllerChoice(
    string Id,
    string DisplayResourceKey,
    string? InvariantDisplayValue = null,
    IReadOnlyList<InputBindingDefinition>?
        BindingDefinitions = null,
    IReadOnlyList<string>?
        CompatibleVisualIds = null,
    string? DefaultVisualId = null,
    IReadOnlyDictionary<EmulationControllerVisualControl, string>?
        VisualCommandIds = null,
    IReadOnlyDictionary<string, IReadOnlyList<InputBindingDefinition>>?
        VisualBindingDefinitions = null)
{
    /// <summary>Descriptions des commandes émulées fournies par le module propriétaire.</summary>
    public IReadOnlyDictionary<string, PeripheralHardwareDefinition> EmulatedPeripherals { get; init; }
        = System.Collections.Frozen.FrozenDictionary<string, PeripheralHardwareDefinition>.Empty;

    public PeripheralHardwareCategory Category
    { get; init; }

    public bool IsSupportedByEmulator
    { get; init; } = true;

    public IReadOnlyDictionary<
        string,
        IReadOnlyList<EmulationControllerOutputDefinition>>?
        VisualOutputDefinitions
    { get; init; }

    public IReadOnlyDictionary<
        string,
        IReadOnlyList<PeripheralControlBinding>>
        PeripheralControlBindings
    { get; init; } =
            new Dictionary<
                string,
                IReadOnlyList<PeripheralControlBinding>>(
                    StringComparer.Ordinal);
    public IReadOnlyList<PeripheralControlBinding>
        GetControlBindings(string? peripheralId)
    {
        return PeripheralControlBindingFunctions.Resolve(
            peripheralId,
            PeripheralControlBindings);
    }

}
