namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralProjectionFunctions
{
    internal static void Project(
        EmulationPeripheralFrameState frame,
        EmulationInputSnapshot snapshot)
    {
        var ports = frame.Ports;

        for (int index = 0; index < ports.Count; index++)
        {
            ProjectPort(ports[index], snapshot);
        }
    }

    private static void ProjectPort(
        EmulationPeripheralState state,
        EmulationInputSnapshot snapshot)
    {
        for (int index = 0; index < state.InputCount; index++)
        {
            var pressure =
                EmulationPeripheralEvaluationFunctions
                    .EvaluateBinding(
                        state.GetBinding(index),
                        snapshot);

            state.SetInput(index, pressure);
        }

        for (int index = 0; index < state.AxisCount; index++)
        {
            ProjectAxis(
                state,
                index,
                state.Prepared.Axes[index],
                snapshot);
        }
    }

    private static void ProjectAxis(
        EmulationPeripheralState state,
        int index,
        EmulationPeripheralPreparedAxis axis,
        EmulationInputSnapshot snapshot)
    {
        var definition = axis.Definition;

        bool negativePressed = state.IsNegativePressed(index);
        
        bool positivePressed = state.IsPositivePressed(index);

        switch (definition.Mode)
        {
            case EmulationInputAxisMode.Analog:

                state.SetAxis(
                    index,
                    EmulationPeripheralAxisFunctions
                        .ResolveAnalogValue(
                            axis.ControllerSource,
                            negativePressed,
                            positivePressed,
                            axis.Inverted,
                            snapshot));

                break;

            case EmulationInputAxisMode.Relative:

                ProjectRelativeAxis(
                    state,
                    index,
                    axis,
                    negativePressed,
                    positivePressed,
                    snapshot);

                break;

            case EmulationInputAxisMode.Absolute:

                ProjectAbsoluteAxis(
                    state,
                    index,
                    axis,
                    negativePressed,
                    positivePressed,
                    snapshot);

                break;

            default:

                state.SetAxis(index, 0f);

                break;
        }
    }

    private static void ProjectRelativeAxis(
        EmulationPeripheralState state,
        int index,
        EmulationPeripheralPreparedAxis axis,
        bool negativePressed,
        bool positivePressed,
        EmulationInputSnapshot snapshot)
    {
        if (negativePressed || positivePressed
            || axis.SystemPointerSource is null)
        {
            var value =
                EmulationPeripheralAxisFunctions
                    .ResolveAnalogValue(
                        axis.ControllerSource,
                        negativePressed,
                        positivePressed,
                        axis.Inverted,
                        snapshot);

            state.SetAxis(index, value);
            return;
        }

        state.SetAxis(index, 0f);

        int movement =
            EmulationPeripheralPointerFunctions
                .ReadSystemPointerMovement(
                    axis.SystemPointerSource,
                    snapshot);

        int sensitivity =
            state.Prepared.PointerSettings?.SensitivityPercent
            ?? EmulationPointerCommandIds.Percent;

        ref var axisState = ref state.GetAxisState(index);

        movement =
            EmulationPeripheralPointerFunctions.ScaleMovement(
                movement,
                sensitivity,
                axis.Inverted,
                ref axisState);

        state.AddMovement(index, movement);
    }

    private static void ProjectAbsoluteAxis(
        EmulationPeripheralState state,
        int index,
        EmulationPeripheralPreparedAxis axis,
        bool negativePressed,
        bool positivePressed,
        EmulationInputSnapshot snapshot)
    {
        if (negativePressed || positivePressed
            || axis.SystemPointerSource is null)
        {
            var value =
                EmulationPeripheralAxisFunctions
                    .ResolveAnalogValue(
                        axis.ControllerSource,
                        negativePressed,
                        positivePressed,
                        axis.Inverted,
                        snapshot);

            state.SetAxis(index, value);
            return;
        }

        int movement =
            EmulationPeripheralPointerFunctions
                .ReadSystemPointerMovement(
                    axis.SystemPointerSource,
                    snapshot);

        int sensitivity =
            state.Prepared.PointerSettings?.SensitivityPercent
            ?? EmulationPointerCommandIds.Percent;

        ref var axisState = ref state.GetAxisState(index);

        long delta = movement;

        if (axis.Inverted)
            delta = -delta;

        long scaled =
            delta
            * EmulationPointerCommandIds.NormalizedUnitsPerPixel
            * sensitivity
            + axisState.Remainder;

        axisState.Remainder =
            scaled % EmulationPointerCommandIds.Percent;

        axisState.Position = Math.Clamp(
            axisState.Position
                + scaled / EmulationPointerCommandIds.Percent,
            -short.MaxValue,
            short.MaxValue);

        state.SetAxis(
            index,
            (float)axisState.Position / short.MaxValue);
    }
}
