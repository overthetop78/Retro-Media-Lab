using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.App.Functions.Input.Bindings;

internal static class EmulationPeripheralBindingValidationFunctions
{
    internal static IReadOnlyList<EmulationPeripheralBindingConflict>
        Validate(
            EmulationPeripheralSettings settings,
            IReadOnlyCollection<string> reservedBindings)
    {
        return EmulationSdk.PeripheralProcessing.ValidateBindings(
            settings,
            reservedBindings,
            InputBindingSyntax.Conflicts,
            IsWindowsReserved);
    }

    private static bool IsWindowsReserved(string binding)
    {
        return InputBindingSyntax.TryGetKeyboardChord(
                   binding,
                   out var chord)
            && KeyboardChordFunctions.IsWindowsReserved(chord);
    }
}

