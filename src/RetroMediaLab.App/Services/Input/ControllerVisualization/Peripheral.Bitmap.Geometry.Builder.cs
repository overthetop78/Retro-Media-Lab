using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralBitmapConstants;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.Emulation.Enums;
using System.Windows;
using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralBitmapGeometryBuilder
{
    internal static IReadOnlyList<PeripheralSvgCommandGeometry> Build(
        IReadOnlyList<ControllerVisualZone> zones,
        IReadOnlyDictionary<EmulationControllerVisualControl, string> commands)
    {
        var result = new List<PeripheralSvgCommandGeometry>(
            zones.Count);

        foreach (var zone in zones)
        {
            if (!commands.TryGetValue(
                    zone.Control,
                    out var commandId))
            {
                continue;
            }

            var geometry = CreateGeometry(zone);

            if (geometry is null)
                continue;

            geometry.Freeze();

            result.Add(new PeripheralSvgCommandGeometry(
                commandId,
                zone.Control.ToString(),
                null,
                [geometry],
                [geometry],
                []));
        }

        return result.AsReadOnly();
    }

    private static Geometry? CreateGeometry(
        ControllerVisualZone zone)
    {
        if (zone.WidthPercent <= 0
            || zone.HeightPercent <= 0)
        {
            return null;
        }

        var bounds = new Rect(
            zone.XPercent,
            zone.YPercent,
            zone.WidthPercent,
            zone.HeightPercent);

        return zone.Shape switch
        {
            ControllerVisualZoneShape.Ellipse =>
                new EllipseGeometry(bounds),

            ControllerVisualZoneShape.RoundedRectangle =>
                CreateRoundedRectangle(bounds),

            ControllerVisualZoneShape.DirectionalPad =>
                CreateDirection(bounds, zone.Control),

            ControllerVisualZoneShape.JoystickDirection =>
                CreateDirection(bounds, zone.Control),

            _ => null
        };
    }

    private static Geometry CreateRoundedRectangle(
        Rect bounds)
    {
        double radius =
            Math.Min(bounds.Width, bounds.Height) / CornerRadiusDivisor;

        return new RectangleGeometry(
            bounds,
            radius,
            radius);
    }

    private static Geometry? CreateDirection(
        Rect bounds,
        EmulationControllerVisualControl control)
    {
        double x = bounds.X;
        double y = bounds.Y;

        double width = bounds.Width;
        double height = bounds.Height;

        var center = new Point(
            x + width / 2,
            y + height / 2);

        Point[]? points = control switch
        {
            EmulationControllerVisualControl.DirectionUp =>
            [
                new(x, y),
                new(x + width, y),
                center
            ],

            EmulationControllerVisualControl.DirectionDown =>
            [
                new(x, y + height),
                new(x + width, y + height),
                center
            ],

            EmulationControllerVisualControl.DirectionLeft =>
            [
                new(x, y),
                new(x, y + height),
                center
            ],

            EmulationControllerVisualControl.DirectionRight =>
            [
                new(x + width, y),
                new(x + width, y + height),
                center
            ],

            _ => null
        };

        if (points is null)
            return null;

        var geometry = new StreamGeometry();

        using (var context = geometry.Open())
        {
            context.BeginFigure(
                points[0],
                isFilled: true,
                isClosed: true);

            context.LineTo(points[1], true, false);
            context.LineTo(points[2], true, false);
        }

        return geometry;
    }
}
