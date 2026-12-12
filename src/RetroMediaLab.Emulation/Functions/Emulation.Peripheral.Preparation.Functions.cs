using System.Collections.ObjectModel;

namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralPreparationFunctions
{
    internal static IReadOnlyList<EmulationPeripheralPreparedPort> Prepare(
        EmulationPeripheralSettings settings)
    {
        var resolved =
            EmulationPeripheralTopologyFunctions.Resolve(settings);

        var result =
            new List<EmulationPeripheralPreparedPort>(resolved.Count);

        foreach (var port in resolved)
        {
            if (port.SelectedPeripheral is null)
                continue;

            result.Add(PreparePort(port));
        }

        return result.AsReadOnly();
    }

    private static EmulationPeripheralPreparedPort PreparePort(
        EmulationPeripheralResolvedPort port)
    {
        var peripheral = port.SelectedPeripheral!;
        var bindings = port.Bindings;

        var inputs = new Dictionary<string, string>(
            StringComparer.Ordinal);

        var compiledInputs = new Dictionary<
            string,
            EmulationPeripheralPreparedBinding>(
                StringComparer.Ordinal);

        foreach (var definition in peripheral.InputDefinitions)
        {
            var binding =
                EmulationPeripheralConfigurationFunctions
                    .GetInputBinding(bindings, definition);

            inputs.Add(definition.Id, binding);

            compiledInputs.Add(
                definition.Id,
                EmulationPeripheralBindingFunctions.Compile(binding));
        }

        var pointerSettings =
            EmulationPeripheralConfigurationFunctions
                .GetPointerSettings(bindings, peripheral);

        var axes = new List<EmulationPeripheralPreparedAxis>(
            peripheral.AxisDefinitions.Count);

        foreach (var definition in peripheral.AxisDefinitions)
        {
            axes.Add(PrepareAxis(
                definition,
                bindings,
                inputs,
                compiledInputs,
                pointerSettings));
        }

        var outputs = new Dictionary<
            string, EmulationControllerOutputBinding>(
                StringComparer.Ordinal);

        foreach (var definition in peripheral.OutputDefinitions)
        {
            if (bindings.OutputBindings.TryGetValue(
                definition.Id, out var output))
            {
                outputs.Add(definition.Id, output);
            }
        }

        return new EmulationPeripheralPreparedPort(
            port.Port.Id,
            peripheral,
            new ReadOnlyDictionary<string, string>(inputs),
            axes.AsReadOnly(),
            pointerSettings,
            new ReadOnlyDictionary<
                string, EmulationControllerOutputBinding>(outputs))
        {
            CompiledInputs = new ReadOnlyDictionary<
                string,
                EmulationPeripheralPreparedBinding>(compiledInputs)
        };
    }

    private static EmulationPeripheralPreparedAxis PrepareAxis(
        EmulationPeripheralAxisDefinition definition,
        EmulationPeripheralBindings bindings,
        IReadOnlyDictionary<string, string> inputs,
        IReadOnlyDictionary<
            string,
            EmulationPeripheralPreparedBinding> compiledInputs,
        EmulationPeripheralPointerSettings? pointerSettings)
    {
        var source =
            EmulationPeripheralConfigurationFunctions
                .GetAxisBinding(bindings, definition);

        var inverted =
            EmulationPeripheralConfigurationFunctions
                .IsAxisInverted(bindings, definition);

        var negative = GetDirectionBinding(
            definition.NegativeCommandId, inputs);

        var positive = GetDirectionBinding(
            definition.PositiveCommandId, inputs);

        EmulationPeripheralAxisSource? controllerSource = null;
        string? systemPointerSource = null;

        if (!string.IsNullOrWhiteSpace(source))
        {
            if (source is EmulationPeripheralConstants.SystemPointerX or EmulationPeripheralConstants.SystemPointerY)
            {
                if (pointerSettings is null)
                {
                    throw new InvalidOperationException(
                        string.Format(EmulationPeripheralConstants.AxisRequiresPointer, definition.Id));
                }

                if (pointerSettings.UseSystemPointer)
                    systemPointerSource = source;
            }
            else
            {
                controllerSource =
                    EmulationPeripheralAxisFunctions
                        .ResolveAxisSource(source);

                if (controllerSource is null)
                {
                    throw new InvalidOperationException(
                        string.Format(EmulationPeripheralConstants.InvalidAxisSource, source, definition.Id));
                }
            }
        }

        return new EmulationPeripheralPreparedAxis(
            definition,
            controllerSource,
            systemPointerSource,
            negative,
            positive,
            inverted)
        {
            NegativeInput = definition.NegativeCommandId is { } negativeId
                ? compiledInputs[negativeId]
                : EmulationPeripheralPreparedBinding.Empty,

            PositiveInput = definition.PositiveCommandId is { } positiveId
                ? compiledInputs[positiveId]
                : EmulationPeripheralPreparedBinding.Empty
        };
    }

    private static string GetDirectionBinding(
        string? commandId,
        IReadOnlyDictionary<string, string> inputs)
    {
        if (commandId is null)
            return string.Empty;

        if (!inputs.TryGetValue(commandId, out var binding))
        {
            throw new InvalidOperationException(
                string.Format(EmulationPeripheralConstants.UnknownAxisDirection, commandId));
        }

        return binding;
    }
}
