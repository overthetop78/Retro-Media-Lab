using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Services;

public static class PeripheralPhysicalControlProjection
{
    public static void Project(
        IReadOnlyList<PeripheralPhysicalControlMapping> mappings,
        IReadOnlyDictionary<string, float> sources,
        Span<PeripheralControlValue> destination)
    {
        if (destination.Length < mappings.Count)
        {
            throw new ArgumentException(
                RetroMediaLab.Infrastructure.Hardware.Input.Constants.PeripheralPhysicalDiagnostics.DestinationTooSmall,
                nameof(destination));
        }

        for (int index = 0;
             index < mappings.Count;
             index++)
        {
            var mapping = mappings[index];

            float value = 0f;

            if (sources.TryGetValue(
                    mapping.SourceId,
                    out float source)
                && float.IsFinite(source))
            {
                value = Math.Clamp(
                    source * mapping.Scale
                        + mapping.Offset,

                    mapping.Minimum,

                    mapping.Maximum);
            }

            destination[index] =
                new PeripheralControlValue(
                    mapping.ControlId,
                    mapping.PositionId,
                    value);
        }
    }
}
