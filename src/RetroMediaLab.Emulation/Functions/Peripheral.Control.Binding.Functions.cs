using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Emulation.Functions;

internal static class PeripheralControlBindingFunctions
{
    internal static IReadOnlyList<PeripheralControlBinding>
        Resolve(
            string? peripheralId,
            IReadOnlyDictionary<
                string,
                IReadOnlyList<PeripheralControlBinding>>
                bindings)
    {
        if (peripheralId is null)
            return [];

        return bindings.TryGetValue(
            peripheralId,
            out var result)
                ? result
                : [];
    }
}
