using RetroMediaLab.Emulation.Constants;

namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationInputAxisMapping
{
    internal static short Map(string? positive, string? negative, EmulationInputAxisMode mode, int maximum,
        int sensitivityPercent, ref EmulationInputAxisState state, EmulationInputSnapshot snapshot,
        EmulationControllerState controller, int deadZonePercent)
    {
        if (maximum is <= 0 or > short.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximum));
        long movement = 0;
        float Pressure(string? expression, int sign)
        {
            if (string.IsNullOrWhiteSpace(expression)) return 0;
            if (expression.Contains('+') && !expression.EndsWith('+'))
            {
                long combinedMovement = 0;
                bool hasMovement = false;
                foreach (string part in expression.Split('+', StringSplitOptions.TrimEntries))
                {
                    if (TryMovement(part, snapshot, out long component))
                    {
                        combinedMovement += component;
                        hasMovement = true;
                    }
                    else if (EmulationInputMappingFunctions.InputSourcePressure(part, controller, snapshot) <= .5f) return 0;
                }
                if (hasMovement)
                {
                    movement += sign * combinedMovement;
                    return 0;
                }
            }
            if (TryMovement(expression, snapshot, out long delta))
            {
                movement += sign * delta;
                return 0;
            }
            var source = EmulationInputMappingFunctions.ResolveSourceController(expression, snapshot.Controllers, controller);
            float value = EmulationInputMappingFunctions.InputSourcePressure(expression, source, snapshot);
            return expression.StartsWith(EmulationInputMappingConstants.ControllerPrefix, StringComparison.OrdinalIgnoreCase)
                ? EmulationInputMappingFunctions.ApplyDeadZone(value, deadZonePercent) : value;
        }
        float level = Pressure(positive, 1) - Pressure(negative, -1);
        long scaled = movement * sensitivityPercent + state.Remainder;
        if (mode == EmulationInputAxisMode.Relative)
        {
            state.Remainder = scaled % EmulationPointerCommandIds.Percent;
            return (short)Math.Clamp((long)Math.Round(level * maximum) + scaled / EmulationPointerCommandIds.Percent, -maximum, maximum);
        }
        scaled = movement * EmulationPointerCommandIds.NormalizedUnitsPerPixel * sensitivityPercent + state.Remainder;
        state.Position = Math.Clamp(state.Position + scaled / EmulationPointerCommandIds.Percent, -maximum, maximum);
        state.Remainder = scaled % EmulationPointerCommandIds.Percent;
        return (short)Math.Clamp((long)Math.Round(level * maximum) + state.Position, -maximum, maximum);
    }

    private static bool TryMovement(string expression, EmulationInputSnapshot snapshot, out long movement)
    {
        movement = 0;
        if (!expression.StartsWith(EmulationPointerCommandIds.MousePrefix, StringComparison.OrdinalIgnoreCase)) return false;
        int separator = expression.LastIndexOf(':');
        string command = expression[(separator + 1)..];
        if (command is not (EmulationPointerCommandIds.MoveLeft or EmulationPointerCommandIds.MoveRight
            or EmulationPointerCommandIds.MoveUp or EmulationPointerCommandIds.MoveDown
            or EmulationPointerCommandIds.WheelUp or EmulationPointerCommandIds.WheelDown)) return false;
        var pointer = separator == EmulationPointerCommandIds.MousePrefix.Length - 1 ? snapshot.Pointer
            : snapshot.Pointers.FirstOrDefault(item => string.Equals(item.DeviceId,
                expression[EmulationPointerCommandIds.MousePrefix.Length..separator], StringComparison.OrdinalIgnoreCase));
        if (pointer is null) return true;
        movement = command switch
        {
            EmulationPointerCommandIds.MoveRight => Math.Max(0L, pointer.DeltaX),
            EmulationPointerCommandIds.MoveLeft => Math.Max(0L, -(long)pointer.DeltaX),
            EmulationPointerCommandIds.MoveDown => Math.Max(0L, pointer.DeltaY),
            EmulationPointerCommandIds.WheelUp => Math.Max(0L, pointer.Wheel),
            EmulationPointerCommandIds.WheelDown => Math.Max(0L, -(long)pointer.Wheel),
            _ => Math.Max(0L, -(long)pointer.DeltaY)
        };
        return true;
    }
}
