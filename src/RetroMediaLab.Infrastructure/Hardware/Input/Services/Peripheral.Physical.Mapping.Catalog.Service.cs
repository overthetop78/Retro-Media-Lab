using System.Diagnostics.CodeAnalysis;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Services;

public sealed class PeripheralPhysicalMappingCatalogService
    : IPeripheralPhysicalMappingCatalog
{
    public bool TryGet(
        string peripheralId,
        string backendId,
        string? interfaceId,

        [NotNullWhen(true)]
        out PeripheralPhysicalMapping? mapping)
    {
        return PeripheralHardwareCatalog.TryGetPhysicalMapping(
            peripheralId,
            backendId,
            interfaceId,
            out mapping)

            && mapping is not null;
    }
}
