using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static readonly IReadOnlyDictionary<
        (string PeripheralId,
         string BackendId,
         string? InterfaceId),

        PeripheralPhysicalMapping>

        PhysicalMappings = CreatePhysicalMappings();

    public static bool TryGetPhysicalMapping(
        string peripheralId,
        string backendId,
        string? interfaceId,

        out PeripheralPhysicalMapping? mapping)
    {
        if (PhysicalMappings.TryGetValue(
                (
                    peripheralId,
                    backendId,
                    interfaceId
                ),
                out mapping))
        {
            return true;
        }

        if (interfaceId is not null)
        {
            return PhysicalMappings.TryGetValue(
                (
                    peripheralId,
                    backendId,
                    null
                ),
                out mapping);
        }

        mapping = null;

        return false;
    }

    private static IReadOnlyDictionary<
        (string PeripheralId,
         string BackendId,
         string? InterfaceId),

        PeripheralPhysicalMapping>

        CreatePhysicalMappings()
    {
        var mappings = new Dictionary<
            (string PeripheralId,
             string BackendId,
             string? InterfaceId),

            PeripheralPhysicalMapping>();

        RegisterPhysicalMappings(mappings);

        return mappings;
    }

    static partial void RegisterPhysicalMappings(
        Dictionary<
            (string PeripheralId,
             string BackendId,
             string? InterfaceId),

            PeripheralPhysicalMapping> mappings);
}
