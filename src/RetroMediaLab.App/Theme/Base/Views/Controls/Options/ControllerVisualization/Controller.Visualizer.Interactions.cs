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

    private double _interactionPenScale = double.NaN;
    private Pen? _activeInteractionPen;
    private Pen? _hoverInteractionPen;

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

    private void EnsureInteractionPens(double scale)
    {
        if (_interactionPenScale == scale
            && _activeInteractionPen is not null
            && _hoverInteractionPen is not null)
        {
            return;
        }

        double thickness = scale > 0d
            ? HighlightStrokeWidth / scale
            : HighlightStrokeWidth;

        _activeInteractionPen =
            new Pen(ActiveBorder, thickness);

        _hoverInteractionPen =
            new Pen(HoverBorder, thickness);

        _activeInteractionPen.Freeze();

        _hoverInteractionPen.Freeze();

        _interactionPenScale = scale;
    }

    private float ReadArtworkInteractionValue(
        PeripheralSvgCommandGeometry command)
    {
        if (_bitmapProfile is not null
            && IsBitmapAnalogTrigger(command.ControlId))
        {
            return ReadAnalogControlValue(
                command.ControlId);
        }

        return _mode == PeripheralVisualizationMode.Physical

            ? _state.GetPhysicalValue(
                command.ControlId,
                command.PositionId)

            : _state.GetValue(
                command.CommandId);
    }

    private void DrawArtworkInteractions(
        DrawingContext drawingContext)
    {
        if (_commandGeometries.Count == 0)
            return;

        var matrix = GetArtworkTransform();

        double scale = Math.Max(
            Math.Abs(matrix.M11),
            Math.Abs(matrix.M22));

        EnsureInteractionPens(scale);

        drawingContext.PushTransform(
            new MatrixTransform(matrix));

        foreach (var command in _commandGeometries)
        {
            bool hovered = _hoveredTarget == new PeripheralSvgTarget(
                            command.CommandId, command.ControlId, command.PositionId);


            float value = ReadArtworkInteractionValue(command);

            bool analogTrigger =
                _bitmapProfile is not null
                && IsBitmapAnalogTrigger(command.ControlId);

            bool active =
                !command.SuppressActiveHighlight
                && float.IsFinite(value)
                && (analogTrigger
                    ? value > 0f
                    : Math.Abs(value) > ActivationThreshold);


            if (!hovered && !active)
                continue;

            var fill = active
                ? ActiveHighlight
                : HoverHighlight;

            var pen = active

                ? _activeInteractionPen!

                : _hoverInteractionPen!;

            foreach (var geometry in
                command.HighlightGeometries)
            {
                if (analogTrigger && active)
                {
                    DrawAnalogTrigger(
                        drawingContext,
                        geometry,
                        value,
                        pen);
                }
                else
                {
                    drawingContext.DrawGeometry(
                        fill,
                        pen,
                        geometry);
                }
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
