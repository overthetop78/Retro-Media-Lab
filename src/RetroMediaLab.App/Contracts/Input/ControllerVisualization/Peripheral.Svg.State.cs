using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgState
{
    internal static PeripheralSvgState Empty { get; } =
        new();

    internal IReadOnlyDictionary<string, float>
        CommandValues
    { get; init; } =
            new Dictionary<string, float>(
                StringComparer.Ordinal);

    internal IReadOnlyList<PeripheralControlValue>
        PhysicalValues
    { get; init; } = [];

    internal float GetValue(string commandId)
    {
        return CommandValues.TryGetValue(
            commandId,
            out var value)

                ? value

                : 0f;
    }

    internal float GetPhysicalValue(
        string controlId,
        string? positionId = null)
    {
        for (int index = 0;
             index < PhysicalValues.Count;
             index++)
        {
            var value = PhysicalValues[index];

            if (value.ControlId == controlId
                && value.PositionId == positionId)
            {
                return value.Value;
            }
        }

        return 0f;
    }

    internal bool IsActive(string commandId)
        => Math.Abs(GetValue(commandId)) > ActivationThreshold;
}
