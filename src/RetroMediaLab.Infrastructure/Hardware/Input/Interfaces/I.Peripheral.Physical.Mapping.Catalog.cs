using System.Diagnostics.CodeAnalysis;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Interfaces;

public interface IPeripheralPhysicalMappingCatalog
{
    bool TryGet(
        string peripheralId,
        string backendId,
        string? interfaceId,

        [NotNullWhen(true)]
        out PeripheralPhysicalMapping? mapping);
}
