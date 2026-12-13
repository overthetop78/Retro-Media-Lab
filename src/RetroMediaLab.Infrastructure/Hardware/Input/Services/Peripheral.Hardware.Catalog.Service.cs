using System.Diagnostics.CodeAnalysis;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Services;

public sealed class PeripheralHardwareCatalogService : IPeripheralHardwareCatalog
{
    public IReadOnlyDictionary<string, PeripheralHardwareDefinition> All => PeripheralHardwareCatalog.All;
    public PeripheralHardwareDefinition Get(string id) => PeripheralHardwareCatalog.Get(id);
    public bool TryGet(string id, [NotNullWhen(true)] out PeripheralHardwareDefinition? definition)
        => PeripheralHardwareCatalog.TryGet(id, out definition);
    public IEnumerable<PeripheralHardwareDefinition> ByCategory(PeripheralHardwareCategory category)
        => PeripheralHardwareCatalog.ByCategory(category);
    public IEnumerable<PeripheralHardwareDefinition> ByManufacturer(string manufacturer)
        => PeripheralHardwareCatalog.ByManufacturer(manufacturer);
    public IEnumerable<PeripheralHardwareDefinition> ByMachine(string manufacturer, string model)
        => PeripheralHardwareCatalog.ByMachine(manufacturer, model);
}
