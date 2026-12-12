using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralTopologyFunctions
{
    internal static IReadOnlyList<EmulationPeripheralResolvedPort> Resolve(
        EmulationPeripheralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var catalog = settings.Peripherals.ToDictionary(
            peripheral => peripheral.Id,
            StringComparer.Ordinal);

        var result = new List<EmulationPeripheralResolvedPort>();

        var registeredPorts =
            new HashSet<string>(StringComparer.Ordinal);

        var ancestorPeripherals =
            new HashSet<string>(StringComparer.Ordinal);

        foreach (var port in settings.Ports.OrderBy(
            port => port.DisplayOrder))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(port.Id);
            if (port.Id.Contains(EmulationPeripheralConstants.ChildPortSeparator, StringComparison.Ordinal))
                throw new ArgumentException(string.Format(EmulationPeripheralConstants.InvalidRootPort, port.Id));

            if (port.ParentPortId is not null)
            {
                throw new InvalidOperationException(
                    string.Format(EmulationPeripheralConstants.RootPortHasParent, port.Id));
            }

            AppendPort(
                port,
                settings.Configuration,
                catalog,
                registeredPorts,
                ancestorPeripherals,
                result);
        }

        return result.AsReadOnly();
    }

    internal static string CreateChildPortId(
        string parentPortId,
        string peripheralId,
        string localPortId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parentPortId);
        ArgumentException.ThrowIfNullOrWhiteSpace(peripheralId);
        ArgumentException.ThrowIfNullOrWhiteSpace(localPortId);

        return string.Concat(
            parentPortId,
            EmulationPeripheralConstants.ChildPortSeparator,
            Uri.EscapeDataString(peripheralId),
            EmulationPeripheralConstants.ChildPortSeparator,
            Uri.EscapeDataString(localPortId));
    }

    private static void AppendPort(
        EmulationPeripheralPort port,
        EmulationPeripheralConfiguration configuration,
        IReadOnlyDictionary<string, EmulationPeripheralDefinition> catalog,
        HashSet<string> registeredPorts,
        HashSet<string> ancestorPeripherals,
        List<EmulationPeripheralResolvedPort> result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(port.Id);

        if (!registeredPorts.Add(port.Id))
        {
            throw new InvalidOperationException(
                string.Format(EmulationPeripheralConstants.DuplicatePort, port.Id));
        }

        var compatible =
            new List<EmulationPeripheralDefinition>();

        var compatibleIds =
            new HashSet<string>(StringComparer.Ordinal);

        foreach (var peripheralId in port.CompatiblePeripheralIds)
        {
            if (!compatibleIds.Add(peripheralId))
                continue;

            if (!catalog.TryGetValue(peripheralId, out var peripheral))
            {
                throw new InvalidOperationException(
                    string.Format(EmulationPeripheralConstants.UnknownPeripheral, peripheralId, port.Id));
            }

            compatible.Add(peripheral);
        }

        ValidateDeclaredSelection(
            port, port.FixedPeripheralId, compatibleIds);

        ValidateDeclaredSelection(
            port, port.DefaultPeripheralId, compatibleIds);

        var selectedId =
            EmulationPeripheralConfigurationFunctions
                .GetSelectedPeripheralId(port, configuration);

        EmulationPeripheralDefinition? selected = null;

        if (selectedId is not null
            && compatibleIds.Contains(selectedId)
            && catalog.TryGetValue(selectedId, out var candidate)
            && candidate.IsSupportedByEmulator)
        {
            selected = candidate;
        }

        var bindings = EmulationPeripheralConfigurationFunctions.GetBindings(
            configuration, port.Id, selected?.Id ?? string.Empty);

        result.Add(new EmulationPeripheralResolvedPort(
            port,
            compatible.AsReadOnly(),
            selectedId,
            selected,
            bindings));

        if (selected is null || selected.ChildPorts.Count == 0)
            return;

        if (!ancestorPeripherals.Add(selected.Id))
        {
            throw new InvalidOperationException(
                string.Format(EmulationPeripheralConstants.RecursiveTopology, selected.Id, port.Id));
        }

        try
        {
            foreach (var child in selected.ChildPorts.OrderBy(
                child => child.DisplayOrder))
            {
                var resolvedChild = child with
                {
                    Id = CreateChildPortId(
                        port.Id,
                        selected.Id,
                        child.Id),

                    ParentPortId = port.Id,

                    ExtensionId =
                        child.ExtensionId ?? port.ExtensionId
                };

                AppendPort(
                    resolvedChild,
                    configuration,
                    catalog,
                    registeredPorts,
                    ancestorPeripherals,
                    result);
            }
        }
        finally
        {
            ancestorPeripherals.Remove(selected.Id);
        }
    }

    private static void ValidateDeclaredSelection(
        EmulationPeripheralPort port,
        string? peripheralId,
        IReadOnlySet<string> compatibleIds)
    {
        if (peripheralId is null)
            return;

        if (!compatibleIds.Contains(peripheralId))
        {
            throw new InvalidOperationException(
                string.Format(EmulationPeripheralConstants.UndeclaredPeripheral, peripheralId, port.Id));
        }
    }
}


