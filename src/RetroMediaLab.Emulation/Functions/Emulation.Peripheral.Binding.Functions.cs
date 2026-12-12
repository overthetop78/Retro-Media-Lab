namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralBindingFunctions
{
    internal static EmulationPeripheralPreparedBinding Compile(
        string? binding)
    {
        if (string.IsNullOrWhiteSpace(binding))
            return EmulationPeripheralPreparedBinding.Empty;

        var parts = binding.Split(
            EmulationPeripheralConstants.ChordSeparator,
            StringSplitOptions.TrimEntries);

        var sources =
            new EmulationPeripheralInputSource[parts.Length];

        for (int index = 0; index < parts.Length; index++)
        {
            sources[index] = CompileSource(parts[index]);
        }

        return new EmulationPeripheralPreparedBinding(
            Array.AsReadOnly(sources));
    }

    private static EmulationPeripheralInputSource CompileSource(
        string source)
    {
        if (source.StartsWith(
            EmulationInputMappingConstants.ControllerPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return CompileController(source);
        }

        if (source.StartsWith(
            EmulationInputMappingConstants.MousePrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return CompileMouse(source);
        }

        if (source.StartsWith(
            EmulationInputMappingConstants.KeyboardPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            source = source[
                EmulationInputMappingConstants.KeyboardPrefix.Length..];
        }

        return CompileKeyboard(source);
    }

    private static EmulationPeripheralInputSource CompileKeyboard(
        string source)
    {
        switch (source.ToLowerInvariant())
        {
            case EmulationPeripheralConstants.ModifierCtrl:
            case EmulationPeripheralConstants.ModifierControl:
                return new(
                    EmulationPeripheralInputSourceKind.KeyboardControl);

            case EmulationPeripheralConstants.ModifierAlt:
                return new(
                    EmulationPeripheralInputSourceKind.KeyboardAlt);

            case EmulationPeripheralConstants.ModifierShift:
            case EmulationPeripheralConstants.ModifierMaj:
                return new(
                    EmulationPeripheralInputSourceKind.KeyboardShift);
        }

        if (EmulationKeyboardBindingFunctions.TryKey(
            source,
            out var key))
        {
            return new(
                EmulationPeripheralInputSourceKind.Keyboard,
                Key: key);
        }

        throw InvalidSource(source);
    }

    private static EmulationPeripheralInputSource CompileMouse(
        string source)
    {
        var control = source[
            EmulationInputMappingConstants.MousePrefix.Length..];

        var canonical = control.ToLowerInvariant() switch
        {
            EmulationPeripheralConstants.MouseLeftLower =>
                EmulationPeripheralConstants.MouseLeft,

            EmulationPeripheralConstants.MouseRightLower =>
                EmulationPeripheralConstants.MouseRight,

            EmulationPeripheralConstants.MouseMiddleLower =>
                EmulationPeripheralConstants.MouseMiddle,

            EmulationPeripheralConstants.MouseExtended1Lower =>
                EmulationPeripheralConstants.MouseExtended1,

            EmulationPeripheralConstants.MouseExtended2Lower =>
                EmulationPeripheralConstants.MouseExtended2,

            EmulationPeripheralConstants.MouseWheelUpLower =>
                EmulationPointerCommandIds.WheelUp,

            EmulationPeripheralConstants.MouseWheelDownLower =>
                EmulationPointerCommandIds.WheelDown,

            EmulationPeripheralConstants.MouseWheelLeftLower =>
                EmulationPeripheralConstants.MouseWheelLeft,

            EmulationPeripheralConstants.MouseWheelRightLower =>
                EmulationPeripheralConstants.MouseWheelRight,

            _ => null
        };

        if (canonical is null)
            throw InvalidSource(source);

        return new EmulationPeripheralInputSource(
            EmulationPeripheralInputSourceKind.MouseButton,
            ControlId: canonical);
    }

    private static EmulationPeripheralInputSource CompileController(
        string source)
    {
        var deviceId =
            EmulationInputMappingFunctions.ParseControllerDeviceId(
                source);

        var separator = source.LastIndexOf(
            EmulationInputMappingConstants.SourceSeparator);

        if (string.IsNullOrWhiteSpace(deviceId)
            || separator == source.Length - 1)
        {
            throw InvalidSource(source);
        }

        var control = source[(separator + 1)..];

        if (string.IsNullOrWhiteSpace(control))
            throw InvalidSource(source);

        string? axisControlId = null;
        int axisDirection = 0;
        
        if (control.EndsWith(
            EmulationInputMappingConstants.PositiveSuffix,
            StringComparison.OrdinalIgnoreCase))
        {
            axisControlId = control[
                ..^EmulationInputMappingConstants.PositiveSuffix.Length];
        
            axisDirection = 1;
        }
        else if (control.EndsWith(
            EmulationInputMappingConstants.NegativeSuffix,
            StringComparison.OrdinalIgnoreCase))
        {
            axisControlId = control[
                ..^EmulationInputMappingConstants.NegativeSuffix.Length];
        
            axisDirection = -1;
        }
        
        bool isGenericAxis =
            axisControlId is not null
            && axisControlId.StartsWith(
                EmulationInputMappingConstants.AxisPrefix,
                StringComparison.OrdinalIgnoreCase)
            && int.TryParse(
                axisControlId.AsSpan(
                    EmulationInputMappingConstants.AxisPrefix.Length),
                out var axisIndex)
            && axisIndex >= 0;
        
        return new EmulationPeripheralInputSource(
            EmulationPeripheralInputSourceKind.Controller,
            DeviceId: deviceId,
            ControlId: control,
            AxisControlId: axisControlId,
            AxisDirection: axisDirection,
            IsGenericAxis: isGenericAxis);
    }

    private static ArgumentException InvalidSource(string source)
        => new(string.Format(
            EmulationPeripheralConstants.InvalidInputSource,
            source));
}



