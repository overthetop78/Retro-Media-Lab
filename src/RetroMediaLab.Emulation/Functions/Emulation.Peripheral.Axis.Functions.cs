namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralAxisFunctions
{
    internal static EmulationPeripheralAxisSource?
        ResolveAxisSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return null;

        if (!source.StartsWith(
            EmulationInputMappingConstants.ControllerPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var deviceId =
            EmulationInputMappingFunctions.ParseControllerDeviceId(
                source);

        if (string.IsNullOrWhiteSpace(deviceId))
            return null;

        var separator = source.LastIndexOf(
            EmulationInputMappingConstants.SourceSeparator);

        if (separator < 0
            || separator == source.Length - 1)
        {
            return null;
        }

        var control = source[(separator + 1)..];

        if (!control.StartsWith(
            EmulationInputMappingConstants.AxisPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!int.TryParse(
            control.AsSpan(
                EmulationInputMappingConstants.AxisPrefix.Length),
            out var axisIndex)
            || axisIndex < 0)
        {
            return null;
        }

        var prefix = source[..(separator + 1)];

        var axisName =
            EmulationInputMappingConstants.AxisPrefix
            + axisIndex;

        var negative =
            prefix + axisName
            + EmulationInputMappingConstants.NegativeSuffix;

        var positive =
            prefix + axisName
            + EmulationInputMappingConstants.PositiveSuffix;

        return new EmulationPeripheralAxisSource(
            deviceId,
            negative,
            positive)
        {
            NegativeInput =
                EmulationPeripheralBindingFunctions.Compile(
                    negative),

            PositiveInput =
                EmulationPeripheralBindingFunctions.Compile(
                    positive)
        };
    }

    internal static float ReadAxis(
        EmulationPeripheralAxisSource? source,
        EmulationInputSnapshot snapshot)
    {
        if (source is not { } axis)
            return 0f;

        var negative =
            EmulationPeripheralEvaluationFunctions.EvaluateBinding(
                axis.NegativeInput,
                snapshot);

        var positive =
            EmulationPeripheralEvaluationFunctions.EvaluateBinding(
                axis.PositiveInput,
                snapshot);

        return Math.Clamp(
            positive - negative,
            -1f,
            1f);
    }

    internal static float ResolveAnalogValue(
        EmulationPeripheralAxisSource? source,
        bool negativePressed,
        bool positivePressed,
        bool inverted,
        EmulationInputSnapshot snapshot)
    {
        float value;

        if (negativePressed && positivePressed)
        {
            value = 0f;
        }
        else if (negativePressed)
        {
            value = -1f;
        }
        else if (positivePressed)
        {
            value = 1f;
        }
        else
        {
            value = ReadAxis(source, snapshot);
        }

        return inverted ? -value : value;
    }
}
