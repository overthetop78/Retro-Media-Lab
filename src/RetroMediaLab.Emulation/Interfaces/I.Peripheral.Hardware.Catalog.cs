using System.Diagnostics.CodeAnalysis;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Interfaces;

public interface IPeripheralHardwareCatalog
{
    IReadOnlyDictionary<string, PeripheralHardwareDefinition> All { get; }
    PeripheralHardwareDefinition Get(string id);
    bool TryGet(string id, [NotNullWhen(true)] out PeripheralHardwareDefinition? definition);
    IEnumerable<PeripheralHardwareDefinition> ByCategory(PeripheralHardwareCategory category);
    IEnumerable<PeripheralHardwareDefinition> ByManufacturer(string manufacturer);
    IEnumerable<PeripheralHardwareDefinition> ByMachine(string manufacturer, string model);
}
