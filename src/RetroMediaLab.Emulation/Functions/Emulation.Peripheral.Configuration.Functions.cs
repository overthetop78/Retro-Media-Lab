using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralConfigurationFunctions
{
    private static readonly EmulationPeripheralBindings EmptyBindings = new();

    internal static string? GetSelectedPeripheralId(
        EmulationPeripheralPort port,
        EmulationPeripheralConfiguration configuration)
    {
        if (port.FixedPeripheralId is not null)
            return port.FixedPeripheralId;

        return configuration.ConnectedPeripherals.TryGetValue(
            port.Id, out var selected)
            ? selected
            : port.DefaultPeripheralId;
    }

    internal static EmulationPeripheralBindings GetBindings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId)
    {
        if (configuration.Bindings.TryGetValue(portId, out var peripherals)
            && peripherals.TryGetValue(peripheralId, out var bindings))
        {
            return bindings;
        }

        return EmptyBindings;
    }

    internal static string GetInputBinding(
        EmulationPeripheralBindings bindings,
        InputBindingDefinition definition)
    {
        return bindings.InputBindings.TryGetValue(
            definition.Id, out var value)
            ? value
            : definition.DefaultBinding;
    }

    internal static string? GetAxisBinding(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralAxisDefinition definition)
    {
        return bindings.AxisBindings.TryGetValue(
            definition.Id, out var binding)
            ? binding.AxisBinding ?? definition.DefaultAxisBinding
            : definition.DefaultAxisBinding;
    }

    internal static bool IsAxisInverted(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralAxisDefinition definition)
    {
        return definition.SupportsInversion
            && bindings.AxisBindings.TryGetValue(
                definition.Id, out var binding)
            && binding.Inverted;
    }

    internal static EmulationPeripheralPointerSettings? GetPointerSettings(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralDefinition definition)
    {
        if (definition.DefaultPointerSettings is null)
            return null;

        return bindings.PointerSettings
            ?? definition.DefaultPointerSettings;
    }

    internal static EmulationPeripheralConfiguration SelectPeripheral(
        EmulationPeripheralConfiguration configuration,
        EmulationPeripheralPort port,
        string? peripheralId)
    {
        if (port.FixedPeripheralId is not null)
        {
            if (!string.Equals(
                port.FixedPeripheralId,
                peripheralId,
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    string.Format(EmulationPeripheralConstants.FixedPeripheral, port.Id));
            }

            return configuration;
        }

        if (peripheralId is not null
            && !port.CompatiblePeripheralIds.Contains(
                peripheralId, StringComparer.Ordinal))
        {
            throw new ArgumentException(
                string.Format(EmulationPeripheralConstants.IncompatiblePeripheral, peripheralId, port.Id),
                nameof(peripheralId));
        }

        var connected = new Dictionary<string, string?>(
            configuration.ConnectedPeripherals,
            StringComparer.Ordinal);

        if (string.Equals(
            peripheralId,
            port.DefaultPeripheralId,
            StringComparison.Ordinal))
        {
            connected.Remove(port.Id);
        }
        else
        {
            connected[port.Id] = peripheralId;
        }

        return configuration with
        {
            ConnectedPeripherals = connected
        };
    }

    internal static EmulationPeripheralConfiguration SetBindings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        EmulationPeripheralBindings bindings)
    {
        var ports = new Dictionary<
            string,
            IReadOnlyDictionary<string, EmulationPeripheralBindings>>(
                configuration.Bindings,
                StringComparer.Ordinal);

        var peripherals = ports.TryGetValue(portId, out var existing)
            ? new Dictionary<string, EmulationPeripheralBindings>(
                existing, StringComparer.Ordinal)
            : new Dictionary<string, EmulationPeripheralBindings>(
                StringComparer.Ordinal);

        peripherals[peripheralId] = bindings;
        ports[portId] = peripherals;

        return configuration with
        {
            Bindings = ports
        };
    }

    internal static EmulationPeripheralConfiguration SetInputBinding(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        InputBindingDefinition definition,
        string binding)
    {
        ArgumentNullException.ThrowIfNull(binding);

        var current = GetBindings(
            configuration, portId, peripheralId);

        var values = new Dictionary<string, string>(
            current.InputBindings,
            StringComparer.Ordinal);

        if (string.Equals(
            binding,
            definition.DefaultBinding,
            StringComparison.Ordinal))
        {
            values.Remove(definition.Id);
        }
        else
        {
            values[definition.Id] = binding;
        }

        return SetBindings(
            configuration,
            portId,
            peripheralId,
            current with { InputBindings = values });
    }

    internal static EmulationPeripheralConfiguration SetAxisBinding(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        EmulationPeripheralAxisDefinition definition,
        EmulationPeripheralAxisBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);

        if (binding.Inverted && !definition.SupportsInversion)
        {
            throw new ArgumentException(
                string.Format(EmulationPeripheralConstants.AxisInversionUnsupported, definition.Id),
                nameof(binding));
        }

        var current = GetBindings(
            configuration, portId, peripheralId);

        var values = new Dictionary<
            string, EmulationPeripheralAxisBinding>(
                current.AxisBindings,
                StringComparer.Ordinal);

        var normalized = binding with
        {
            AxisBinding = string.Equals(
                binding.AxisBinding,
                definition.DefaultAxisBinding,
                StringComparison.Ordinal)
                ? null
                : binding.AxisBinding
        };

        if (normalized.AxisBinding is null && !normalized.Inverted)
            values.Remove(definition.Id);
        else
            values[definition.Id] = normalized;

        return SetBindings(
            configuration,
            portId,
            peripheralId,
            current with { AxisBindings = values });
    }

    internal static EmulationPeripheralConfiguration SetPointerSettings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        EmulationPeripheralDefinition definition,
        EmulationPeripheralPointerSettings? settings)
    {
        if (definition.DefaultPointerSettings is null)
        {
            throw new InvalidOperationException(
                string.Format(EmulationPeripheralConstants.PointerSettingsUnsupported, definition.Id));
        }

        if (settings is not null && settings.SensitivityPercent <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(settings));
        }

        var current = GetBindings(
            configuration, portId, definition.Id);

        return SetBindings(
            configuration,
            portId,
            definition.Id,
            current with
            {
                PointerSettings =
                    settings == definition.DefaultPointerSettings
                        ? null
                        : settings
            });
    }

    internal static EmulationPeripheralConfiguration RestoreDefaults(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId)
    {
        if (!configuration.Bindings.TryGetValue(portId, out var existing)
            || !existing.ContainsKey(peripheralId))
        {
            return configuration;
        }

        var ports = new Dictionary<
            string,
            IReadOnlyDictionary<string, EmulationPeripheralBindings>>(
                configuration.Bindings,
                StringComparer.Ordinal);

        var peripherals =
            new Dictionary<string, EmulationPeripheralBindings>(
                existing, StringComparer.Ordinal);

        peripherals.Remove(peripheralId);

        if (peripherals.Count == 0)
            ports.Remove(portId);
        else
            ports[portId] = peripherals;

        return configuration with
        {
            Bindings = ports
        };
    }
}


