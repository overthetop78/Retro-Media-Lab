using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralBitmapConstants;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Contracts;
using System.Windows;
using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralBitmapGeometryBuilder
{
    internal static IReadOnlyList<PeripheralSvgCommandGeometry>
        Build(
            IReadOnlyList<ControllerVisualZone> zones,
            IReadOnlyDictionary<
                EmulationControllerVisualControl,
                string> commands,
            IReadOnlyList<PeripheralControlBinding> bindings)
    {
        var result =
            new List<PeripheralSvgCommandGeometry>(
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

            var binding = FindBinding(
                bindings,
                commandId);

            result.Add(
                new PeripheralSvgCommandGeometry(
                    commandId,

                    binding?.ControlId
                        ?? zone.Control.ToString(),

                    binding?.PositionId,

                    [geometry],
                    [geometry],
                    [])
                {
                    SuppressActiveHighlight =
                        zone.Shape ==
                            ControllerVisualZoneShape.JoystickDirection
                });
        }

        return result.AsReadOnly();
    }

    private static PeripheralControlBinding? FindBinding(
        IReadOnlyList<PeripheralControlBinding> bindings,
        string commandId)
    {
        PeripheralControlBinding? result = null;

        for (int index = 0;
             index < bindings.Count;
             index++)
        {
            var binding = bindings[index];

            if (binding.CommandId != commandId)
                continue;

            if (result is not null)
                return null;

            result = binding;
        }

        return result;
    }

    internal static IReadOnlyList<PeripheralSvgCommandGeometry>
        BuildPhysical(
            IReadOnlyList<ControllerVisualZone> zones,
            IReadOnlyDictionary<
                EmulationControllerVisualControl,
                PeripheralControlBinding> bindings)
    {
        var result =
            new List<PeripheralSvgCommandGeometry>(
                zones.Count);

        foreach (var zone in zones)
        {
            if (zone.Control is
                EmulationControllerVisualControl.LeftStick
                or EmulationControllerVisualControl.RightStick)
            {
                continue;
            }

            if (!bindings.TryGetValue(
                    zone.Control,
                    out var binding))
            {
                continue;
            }

            var geometry = CreateGeometry(zone);

            if (geometry is null)
                continue;

            geometry.Freeze();

            result.Add(
                new PeripheralSvgCommandGeometry(
                    binding.CommandId,
                    binding.ControlId,
                    binding.PositionId,
                    [geometry],
                    [geometry],
                    [])
                {
                    SuppressActiveHighlight = zone.Shape == ControllerVisualZoneShape.JoystickDirection
                });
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
            EmulationControllerVisualControl.DirectionUp
            or EmulationControllerVisualControl.StickUp
            or EmulationControllerVisualControl.RightStickUp
            or EmulationControllerVisualControl.CUp =>
            [
                new(x, y),
                new(x + width, y),
                center
            ],

            EmulationControllerVisualControl.DirectionDown
            or EmulationControllerVisualControl.StickDown
            or EmulationControllerVisualControl.RightStickDown
            or EmulationControllerVisualControl.CDown =>
            [
                new(x, y + height),
                new(x + width, y + height),
                center
            ],

            EmulationControllerVisualControl.DirectionLeft
            or EmulationControllerVisualControl.StickLeft
            or EmulationControllerVisualControl.RightStickLeft
            or EmulationControllerVisualControl.CLeft =>
            [
                new(x, y),
                new(x, y + height),
                center
            ],

            EmulationControllerVisualControl.DirectionRight
            or EmulationControllerVisualControl.StickRight
            or EmulationControllerVisualControl.RightStickRight
            or EmulationControllerVisualControl.CRight =>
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
