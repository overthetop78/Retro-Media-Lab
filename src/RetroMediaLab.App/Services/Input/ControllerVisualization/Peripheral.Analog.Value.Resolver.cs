using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralAnalogValueResolver
{
    internal static float ReadEmulated(
        PeripheralControlDefinition control,
        IReadOnlyList<PeripheralControlBinding> bindings,
        PeripheralSvgState state)
    {
        if (control.Kind == PeripheralControlKind.Axis
            && control.AxisRange == PeripheralAxisRange.Unipolar)
        {
            return ReadUnipolarBindings(
                control.Id,
                bindings,
                state);
        }

        if (control.Kind == PeripheralControlKind.Axis
            && control.AxisRange == PeripheralAxisRange.Bipolar
            && control.NegativeDirectionId is { } negative
            && control.PositiveDirectionId is { } positive)
        {
            float negativeValue = NormalizeDirection(
                ReadBinding(
                    control.Id,
                    negative,
                    bindings,
                    state));

            float positiveValue = NormalizeDirection(
                ReadBinding(
                    control.Id,
                    positive,
                    bindings,
                    state));

            return Math.Clamp(
                positiveValue - negativeValue,
                -1f,
                1f);
        }

        return ReadBinding(
            control.Id,
            null,
            bindings,
            state);
    }

    private static float ReadUnipolarBindings(
        string controlId,
        IReadOnlyList<PeripheralControlBinding> bindings,
        PeripheralSvgState state)
    {
        float result = 0f;

        for (int index = 0;
             index < bindings.Count;
             index++)
        {
            var binding = bindings[index];

            if (binding.ControlId != controlId
                || binding.PositionId is not null)
            {
                continue;
            }

            float value =
                state.GetValue(binding.CommandId)
                * binding.Scale;

            if (!float.IsFinite(value))
                continue;

            result = Math.Max(
                result,
                Math.Clamp(value, 0f, 1f));
        }

        return result;
    }

    private static float ReadBinding(
        string controlId,
        string? positionId,
        IReadOnlyList<PeripheralControlBinding> bindings,
        PeripheralSvgState state)
    {
        for (int index = 0;
             index < bindings.Count;
             index++)
        {
            var binding = bindings[index];

            if (binding.ControlId != controlId
                || binding.PositionId != positionId)
            {
                continue;
            }

            float value = state.GetValue(
                binding.CommandId);

            return float.IsFinite(value)
                ? value
                : 0f;
        }

        return 0f;
    }

    private static float NormalizeDirection(float value)
    {
        return float.IsFinite(value)

            ? Math.Clamp(value, 0f, 1f)

            : 0f;
    }
}
