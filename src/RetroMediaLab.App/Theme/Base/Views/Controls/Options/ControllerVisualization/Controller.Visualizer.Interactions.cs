using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using System.Windows;
using System.Windows.Media;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
{
    private IReadOnlyList<PeripheralSvgCommandGeometry>
        _commandGeometries = [];

    private static readonly Brush ActiveHighlight =
        CreateBrush(
            Color.FromArgb(ActiveAlpha, ActiveRed, ActiveGreen, ActiveBlue));

    private static readonly Brush HoverHighlight =
        CreateBrush(
            Color.FromArgb(HoverAlpha, HoverRed, HoverGreen, HoverBlue));

    private static readonly Brush ActiveBorder =
        CreateBrush(
            Color.FromRgb(ActiveRed, ActiveGreen, ActiveBlue));

    private static readonly Brush HoverBorder =
        CreateBrush(
            Color.FromRgb(HoverRed, HoverGreen, HoverBlue));

    private void RebuildSvgElements()
    {
        _commandGeometries = [];

        if (CurrentPicture is null
            || _commands.Count == 0)
        {
            return;
        }

        if (_layout is null)
            return;

        var elements =
            PeripheralSvgGeometryReader.Read(
                _layout.ResourcePath);

        _commandGeometries =
            PeripheralSvgCommandGeometryBuilder.Build(
                _commands,
                elements);
    }

    private void ReleaseSvgElements()
    {
        _commandGeometries = [];
    }

    private Matrix GetArtworkTransform()
    {
        if (_bitmapProfile is not null)
            return GetBitmapTransform();
        if (CurrentPicture is not { } picture)
            return Matrix.Identity;

        var bounds =
            PeripheralSvgRenderer.CalculateBounds(
                picture,
                ActualWidth,
                ActualHeight);

        if (bounds.IsEmpty)
            return Matrix.Identity;

        var source = picture.CullRect;

        var matrix = Matrix.Identity;

        matrix.Translate(
            -source.Left,
            -source.Top);

        matrix.Scale(
            bounds.Width / source.Width,
            bounds.Height / source.Height);

        matrix.Translate(
            bounds.X,
            bounds.Y);

        return matrix;
    }

    private void DrawArtworkInteractions(
        DrawingContext drawingContext)
    {
        if (_commandGeometries.Count == 0)
            return;

        var matrix = GetArtworkTransform();

        drawingContext.PushTransform(
            new MatrixTransform(matrix));

        foreach (var command in _commandGeometries)
        {
            bool hovered = _hoveredTarget == new PeripheralSvgTarget(
                            command.CommandId, command.ControlId, command.PositionId);


            float value =
                _mode == PeripheralVisualizationMode.Physical

                    ? _state.GetPhysicalValue(
                        command.ControlId,
                        command.PositionId)

                    : _state.GetValue(
                        command.CommandId);

            bool active =
                Math.Abs(value) > ActivationThreshold;


            if (!hovered && !active)
                continue;

            var fill = active
                ? ActiveHighlight
                : HoverHighlight;

            var border = active
                ? ActiveBorder
                : HoverBorder;

            double scale = Math.Max(
                Math.Abs(matrix.M11),
                Math.Abs(matrix.M22));

            var pen = new Pen(
                border,
                scale > 0 ? HighlightStrokeWidth / scale : HighlightStrokeWidth);

            foreach (var geometry in
                command.HighlightGeometries)
            {
                drawingContext.DrawGeometry(
                    fill,
                    pen,
                    geometry);
            }
        }

        drawingContext.Pop();
    }

    private PeripheralSvgTarget? HitTestArtworkCommand(
        Point position)
    {
        if (!HasArtwork
            || _commandGeometries.Count == 0)
        {
            return null;
        }

        var matrix = GetArtworkTransform();

        if (!matrix.HasInverse)
            return null;

        matrix.Invert();

        var svgPosition =
            matrix.Transform(position);

        for (int index =
                _commandGeometries.Count - 1;
             index >= 0;
             index--)
        {
            var command =
                _commandGeometries[index];

            foreach (var geometry in
                command.HitTestGeometries)
            {
                if (geometry.FillContains(svgPosition))
                {
                    return new PeripheralSvgTarget(
                        command.CommandId,
                        command.ControlId,
                        command.PositionId);
                }
            }
        }

        return null;
    }

    private static Brush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);

        brush.Freeze();

        return brush;
    }
}
