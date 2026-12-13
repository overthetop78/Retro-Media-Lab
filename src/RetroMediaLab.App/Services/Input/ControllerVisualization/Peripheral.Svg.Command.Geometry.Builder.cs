using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Contracts;
using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgCommandGeometryBuilder
{
    internal static IReadOnlyList<PeripheralSvgCommandGeometry>
        Build(
            IReadOnlyList<PeripheralSvgCommand> commands,

            IReadOnlyDictionary<
                string,
                PeripheralSvgElement> elements)
    {
        var result =
            new List<PeripheralSvgCommandGeometry>(
                commands.Count);

        foreach (var command in commands)
        {
            var interaction = command.Interaction;

            result.Add(
                new PeripheralSvgCommandGeometry(
                    command.CommandId,

                    interaction.ControlId,

                    interaction.PositionId,

                    Resolve(
                        interaction.HitTestElementIds,
                        elements),

                    Resolve(
                        interaction.HighlightElementIds,
                        elements),

                    ResolveAnimations(
                        interaction.Animations,
                        elements)));
        }

        return result.AsReadOnly();
    }

    private static IReadOnlyList<Geometry> Resolve(
        IReadOnlyList<string> ids,

        IReadOnlyDictionary<
            string,
            PeripheralSvgElement> elements)
    {
        var result =
            new List<Geometry>(ids.Count);

        foreach (var id in ids)
        {
            if (elements.TryGetValue(
                    id,
                    out var element))
            {
                result.Add(element.Geometry);
            }
        }

        return result.AsReadOnly();
    }

    private static IReadOnlyList<PeripheralSvgAnimationGeometry>
        ResolveAnimations(
            IReadOnlyList<PeripheralSvgAnimation> animations,

            IReadOnlyDictionary<
                string,
                PeripheralSvgElement> elements)
    {
        var result =
            new List<PeripheralSvgAnimationGeometry>(
                animations.Count);

        foreach (var animation in animations)
        {
            if (elements.TryGetValue(
                    animation.ElementId,
                    out var element))
            {
                result.Add(new(
                    animation,
                    element.Geometry));
            }
        }

        return result.AsReadOnly();
    }
}
