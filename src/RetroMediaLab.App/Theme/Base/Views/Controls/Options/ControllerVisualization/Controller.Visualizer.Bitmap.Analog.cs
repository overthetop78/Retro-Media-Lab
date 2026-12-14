using static RetroMediaLab.App.Constants.Input
    .ControllerVisualization.PeripheralBitmapConstants;

using static RetroMediaLab.App.Constants.Input
    .ControllerVisualization.PeripheralSvgConstants;

using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using System.Windows;
using System.Windows.Media;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
{
    private IReadOnlyList<PeripheralBitmapAnalogStick>
        _bitmapAnalogSticks = [];

    private void RebuildBitmapAnalogSticks()
    {
        _bitmapAnalogSticks =
            _bitmapProfile is null

                ? []

                : PeripheralBitmapAnalogBuilder.Build(
                    _bitmapProfile.Zones,
                    _peripheralDefinition);
    }

    private void DrawBitmapAnalogSticks(
        DrawingContext drawingContext)
    {
        var artworkBounds = GetBitmapBounds();

        if (artworkBounds.IsEmpty)
            return;

        foreach (var stick in _bitmapAnalogSticks)
        {
            DrawBitmapAnalogStick(
                drawingContext,
                artworkBounds,
                stick);
        }
    }

    private void DrawBitmapAnalogStick(
        DrawingContext drawingContext,
        Rect artworkBounds,
        PeripheralBitmapAnalogStick stick)
    {
        float x = NormalizeAnalogAxis(
            ReadAnalogControlValue(
                stick.AxisXControlId));

        float y = NormalizeAnalogAxis(
            ReadAnalogControlValue(
                stick.AxisYControlId));

        bool pressed =
            stick.ClickControlId is { } clickControlId
            && ReadAnalogControlValue(clickControlId)
                > ActivationThreshold;

        if (!pressed
            && Math.Abs(x) <= ActivationThreshold
            && Math.Abs(y) <= ActivationThreshold)
        {
            return;
        }

        var bounds = stick.Bounds;

        double width =
            artworkBounds.Width
            * bounds.Width / PercentExtent;

        double height =
            artworkBounds.Height
            * bounds.Height / PercentExtent;

        double size = Math.Min(width, height);

        double movement =
            size * StickMovementRatio;

        double radius =
            size * StickRadiusRatio;

        double centerX =
            artworkBounds.X
            + artworkBounds.Width
                * bounds.X / PercentExtent
            + width / 2d;

        double centerY =
            artworkBounds.Y
            + artworkBounds.Height
                * bounds.Y / PercentExtent
            + height / 2d;

        var position = new Point(
            centerX + x * movement,
            centerY - y * movement);

        drawingContext.DrawEllipse(
            pressed
                ? ActiveHighlight
                : HoverHighlight,

            pressed
                ? BitmapAnalogPens.Pressed
                : BitmapAnalogPens.Movement,

            position,
            radius,
            radius);
    }

    private float ReadAnalogControlValue(
        string controlId)
    {
        if (_mode == PeripheralVisualizationMode.Physical)
        {
            return _state.GetPhysicalValue(
                controlId);
        }

        if (_peripheralDefinition is null)
            return 0f;

        var controls =
            _peripheralDefinition.Controls;

        for (int index = 0;
             index < controls.Count;
             index++)
        {
            var control = controls[index];

            if (control.Id != controlId)
                continue;

            return PeripheralAnalogValueResolver
                .ReadEmulated(
                    control,
                    _controlBindings,
                    _state);
        }

        return 0f;
    }

    private static float NormalizeAnalogAxis(
        float value)
    {
        return float.IsFinite(value)

            ? Math.Clamp(value, -1f, 1f)

            : 0f;
    }

    private static class BitmapAnalogPens
    {
        internal static readonly Pen Pressed = CreateBitmapAnalogPen(ActiveBorder);
        internal static readonly Pen Movement = CreateBitmapAnalogPen(HoverBorder);
    }

    private static Pen CreateBitmapAnalogPen(
        Brush brush)
    {
        var pen = new Pen(
            brush,
            StickStrokeWidth);

        pen.Freeze();

        return pen;
    }
}
