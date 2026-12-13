using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Functions;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationInputBindingSet(
    IReadOnlyList<InputBindingDefinition> Definitions,

    IReadOnlyDictionary<string, string> Values,

    EmulationInputSource Sources,

    bool PrefixKeyboardSource = false,

    IReadOnlyList<string>? CompatibleVisualIds = null,

    string? DefaultVisualId = null,

    IReadOnlyDictionary<
        EmulationControllerVisualControl,
        string>? VisualCommandIds = null)
{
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
