namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralEvaluationFunctions
{
    internal static float EvaluateBinding(
        EmulationPeripheralPreparedBinding binding,
        EmulationInputSnapshot snapshot)
    {
        var sources = binding.Sources;

        if (sources.Count == 0)
            return 0f;

        float pressure = 1f;

        for (int index = 0; index < sources.Count; index++)
        {
            var value = EvaluateSource(
                sources[index],
                snapshot);

            if (!float.IsFinite(value) || value <= 0f)
                return 0f;

            pressure = Math.Min(pressure, value);
        }

        return pressure;
    }

    internal static bool IsPressed(
        EmulationPeripheralPreparedBinding binding,
        EmulationInputSnapshot snapshot)
    {
        return EvaluateBinding(binding, snapshot)
            > EmulationInputMappingConstants.PressedThreshold;
    }

    internal static float EvaluateSource(
        EmulationPeripheralInputSource source,
        EmulationInputSnapshot snapshot)
    {
        return source.Kind switch
        {
            EmulationPeripheralInputSourceKind.Keyboard =>
                snapshot.Keys.Contains(source.Key) ? 1f : 0f,

            EmulationPeripheralInputSourceKind.KeyboardControl =>
                snapshot.Keys.Contains(EmulationKey.LeftControl)
                || snapshot.Keys.Contains(EmulationKey.RightControl)
                    ? 1f : 0f,

            EmulationPeripheralInputSourceKind.KeyboardAlt =>
                snapshot.Keys.Contains(EmulationKey.LeftAlt)
                || snapshot.Keys.Contains(EmulationKey.RightAlt)
                    ? 1f : 0f,

            EmulationPeripheralInputSourceKind.KeyboardShift =>
                snapshot.Keys.Contains(EmulationKey.LeftShift)
                || snapshot.Keys.Contains(EmulationKey.RightShift)
                    ? 1f : 0f,

            EmulationPeripheralInputSourceKind.MouseButton =>
                ReadMouseButton(
                    source.ControlId,
                    snapshot.Pointer) ? 1f : 0f,

            EmulationPeripheralInputSourceKind.Controller =>
                ReadController(source, snapshot),

            _ => 0f
        };
    }

    private static float ReadController(
        EmulationPeripheralInputSource source,
        EmulationInputSnapshot snapshot)
    {
        if (string.IsNullOrEmpty(source.DeviceId)
            || string.IsNullOrEmpty(source.ControlId))
        {
            return 0f;
        }

        var controller =
            EmulationInputMappingFunctions.ResolveController(
                source.DeviceId,
                snapshot.Controllers,
                -1);

        if (ReferenceEquals(
            controller,
            EmulationControllerState.Empty))
        {
            return 0f;
        }

        return EmulationInputMappingFunctions
            .PreparedControllerPressure(source, controller);
    }

    private static bool ReadMouseButton(
        string? command,
        EmulationPointerState pointer)
    {
        return command switch
        {
            EmulationPeripheralConstants.MouseLeft =>
                pointer.Left,

            EmulationPeripheralConstants.MouseRight =>
                pointer.Right,

            EmulationPeripheralConstants.MouseMiddle =>
                pointer.Middle,

            EmulationPeripheralConstants.MouseExtended1 =>
                pointer.ExtendedButton1,

            EmulationPeripheralConstants.MouseExtended2 =>
                pointer.ExtendedButton2,

            EmulationPointerCommandIds.WheelUp =>
                pointer.Wheel > 0,

            EmulationPointerCommandIds.WheelDown =>
                pointer.Wheel < 0,

            EmulationPeripheralConstants.MouseWheelLeft =>
                pointer.HorizontalWheel < 0,

            EmulationPeripheralConstants.MouseWheelRight =>
                pointer.HorizontalWheel > 0,

            _ => false
        };
    }
}
