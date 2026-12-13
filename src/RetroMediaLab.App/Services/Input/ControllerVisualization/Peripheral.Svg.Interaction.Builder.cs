using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgInteractionBuilder
{
    internal static IReadOnlyList<PeripheralSvgInteraction>
        Build(PeripheralHardwareDefinition definition)
    {
        var result =
            new List<PeripheralSvgInteraction>();

        foreach (var control in definition.Controls)
        {
            Add(
                result,
                control.Id,
                null,
                control.SvgZones);

            foreach (var position in control.Positions)
            {
                Add(
                    result,
                    control.Id,
                    position.Id,
                    position.SvgZones);
            }
        }

        return result.AsReadOnly();
    }

    private static void Add(
        List<PeripheralSvgInteraction> destination,
        string controlId,
        string? positionId,
        IReadOnlyList<PeripheralSvgZone> zones)
    {
        if (zones.Count == 0)
            return;

        var elements = zones
            .SelectMany(zone => zone.ElementIds)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var hitTest = zones
            .SelectMany(zone => zone.HitTestElementIds)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var highlights = zones
            .SelectMany(zone => zone.HighlightElementIds)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var animations = zones
            .SelectMany(zone => zone.Animations)
            .Distinct()
            .ToArray();

        destination.Add(
            new PeripheralSvgInteraction(
                controlId,

                positionId,

                elements,

                hitTest.Length == 0
                    ? elements
                    : hitTest,

                highlights.Length == 0
                    ? elements
                    : highlights,

                animations));
    }
}
