namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralPointerFunctions
{
    internal static int ScaleMovement(
        int movement,
        int sensitivityPercent,
        bool inverted,
        ref EmulationInputAxisState state)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            sensitivityPercent);

        long delta = movement;

        if (inverted)
            delta = -delta;

        long scaled =
            delta * sensitivityPercent + state.Remainder;

        state.Remainder =
            scaled % EmulationPointerCommandIds.Percent;

        return (int)Math.Clamp(
            scaled / EmulationPointerCommandIds.Percent,
            int.MinValue,
            int.MaxValue);
    }

    internal static int ReadSystemPointerMovement(
        string? source,
        EmulationInputSnapshot snapshot)
    {
        return source switch
        {
            EmulationPeripheralConstants.SystemPointerX => snapshot.Pointer.DeltaX,
            EmulationPeripheralConstants.SystemPointerY => snapshot.Pointer.DeltaY,
            _ => 0
        };
    }
}

