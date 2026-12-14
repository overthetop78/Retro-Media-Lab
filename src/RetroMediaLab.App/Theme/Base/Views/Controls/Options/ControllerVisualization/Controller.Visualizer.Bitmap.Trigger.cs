using static RetroMediaLab.App.Constants.Input
    .ControllerVisualization.PeripheralSvgConstants;

using System.Windows;
using System.Windows.Media;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
{
    private static void DrawAnalogTrigger(
        DrawingContext drawingContext,
        Geometry geometry,
        float value,
        Pen border)
    {
        if (!float.IsFinite(value))
            return;

        value = Math.Clamp(value, 0f, 1f);

        if (value <= ActivationThreshold)
            return;

        var bounds = geometry.Bounds;

        if (bounds.IsEmpty)
            return;

        double height = bounds.Height * value;

        var fillBounds = new Rect(
            bounds.X,
            bounds.Bottom - height,
            bounds.Width,
            height);

        drawingContext.PushClip(geometry);

        drawingContext.DrawRectangle(
            ActiveHighlight,
            null,
            fillBounds);

        drawingContext.Pop();

        drawingContext.DrawGeometry(
            null,
            border,
            geometry);
    }
}
