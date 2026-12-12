namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralAxisFunctions
{
    internal static EmulationPeripheralAxisSource? ResolveAxisSource(
        string? source)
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

        var controlSeparator = source.LastIndexOf(EmulationInputMappingConstants.SourceSeparator);

        if (controlSeparator < 0
            || controlSeparator == source.Length - 1)
        {
            return null;
        }

        var controlName = source[(controlSeparator + 1)..];
        var prefix = source[..(controlSeparator + 1)];

        return controlName switch
        {
            EmulationPeripheralConstants.LeftStickX => new(
                deviceId,
                prefix + EmulationControllerCommandIds.LeftStickLeft,
                prefix + EmulationControllerCommandIds.LeftStickRight),

            EmulationPeripheralConstants.LeftStickY => new(
                deviceId,
                prefix + EmulationControllerCommandIds.LeftStickUp,
                prefix + EmulationControllerCommandIds.LeftStickDown),

            EmulationPeripheralConstants.RightStickX => new(
                deviceId,
                prefix + EmulationControllerCommandIds.RightStickLeft,
                prefix + EmulationControllerCommandIds.RightStickRight),

            EmulationPeripheralConstants.RightStickY => new(
                deviceId,
                prefix + EmulationControllerCommandIds.RightStickUp,
                prefix + EmulationControllerCommandIds.RightStickDown),

            EmulationInputMappingConstants.LeftTrigger or EmulationInputMappingConstants.RightTrigger => new(
                deviceId,
                string.Empty,
                source),

            _ => ResolveGenericAxis(
                deviceId,
                prefix,
                controlName)
        };
    }

    private static EmulationPeripheralAxisSource? ResolveGenericAxis(
        string deviceId,
        string prefix,
        string controlName)
    {
        if (!controlName.StartsWith(
            EmulationInputMappingConstants.AxisPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var number = controlName.AsSpan(
            EmulationInputMappingConstants.AxisPrefix.Length);

        if (!int.TryParse(number, out var index) || index < 0)
            return null;

        return new EmulationPeripheralAxisSource(
            deviceId,
            prefix + controlName
                + EmulationInputMappingConstants.NegativeSuffix,
            prefix + controlName
                + EmulationInputMappingConstants.PositiveSuffix);
    }

    internal static float ReadAxis(
        EmulationPeripheralAxisSource? source,
        EmulationInputSnapshot snapshot)
    {
        if (source is not { } axis)
            return 0f;

        var controller =
            EmulationInputMappingFunctions.ResolveController(
                axis.DeviceId,
                snapshot.Controllers,
                -1);

        if (ReferenceEquals(
            controller,
            EmulationControllerState.Empty))
        {
            return 0f;
        }

        var negative = axis.NegativeSource.Length == 0
            ? 0f
            : EmulationInputMappingFunctions.ControllerSourcePressure(
                axis.NegativeSource,
                controller);

        var positive = axis.PositiveSource.Length == 0
            ? 0f
            : EmulationInputMappingFunctions.ControllerSourcePressure(
                axis.PositiveSource,
                controller);

        return Math.Clamp(positive - negative, -1f, 1f);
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

