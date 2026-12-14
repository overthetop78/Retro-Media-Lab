using RetroMediaLab.Emulation.Contracts;
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static readonly FrozenDictionary<
        string,
        PeripheralHardwareDefinition> Definitions =
            CreateDefinitions();

    public static IReadOnlyDictionary<
        string,
        PeripheralHardwareDefinition> All => Definitions;

    public static PeripheralHardwareDefinition Get(string id)
        => Definitions[id];

    public static bool TryGet(
        string id,
        [NotNullWhen(true)]
        out PeripheralHardwareDefinition? definition)
        => Definitions.TryGetValue(id, out definition);

    public static IEnumerable<PeripheralHardwareDefinition>
        ByCategory(PeripheralHardwareCategory category)
        => Definitions.Values.Where(definition =>
            definition.Category == category
            || definition.AdditionalCategories.Contains(category));

    public static IEnumerable<PeripheralHardwareDefinition>
        ByManufacturer(string manufacturer)
        => Definitions.Values.Where(definition =>
            string.Equals(
                definition.Manufacturer,
                manufacturer,
                StringComparison.OrdinalIgnoreCase));

    public static IEnumerable<PeripheralHardwareDefinition>
        ByMachine(string manufacturer, string model)
        => Definitions.Values.Where(definition =>
            definition.AssociatedMachines.Any(machine =>
                string.Equals(
                    machine.Manufacturer,
                    manufacturer,
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(
                    machine.Model,
                    model,
                    StringComparison.OrdinalIgnoreCase)));

    public static IReadOnlyList<PeripheralHardwareDefinition>
        FindByHardwareIdentity(
            ushort vendorId,
            ushort productId)
        => Definitions.Values.Where(definition =>
            definition.Identities.Any(identity =>
                identity.VendorId == vendorId
                && identity.ProductId == productId))
            .ToArray();

    private static FrozenDictionary<
        string,
        PeripheralHardwareDefinition> CreateDefinitions()
    {
        var definitions = new Dictionary<
            string,
            PeripheralHardwareDefinition>(
                StringComparer.Ordinal);

        RegisterDefinitions(definitions);

        return definitions.ToFrozenDictionary(
            StringComparer.Ordinal);
    }

    private static void RegisterDefinitions(
        Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        RegisterGamepads(definitions);
        RegisterSegaGamepads(definitions);
        RegisterNintendoGamepads(definitions);
    }
}
