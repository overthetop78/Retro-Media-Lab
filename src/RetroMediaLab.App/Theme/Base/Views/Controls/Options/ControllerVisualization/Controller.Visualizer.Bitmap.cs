using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralBitmapConstants;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using System.Windows;
using System.Windows.Media;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
{
    private ControllerArtworkProfile? _bitmapProfile;

    private IReadOnlyDictionary<
        EmulationControllerVisualControl,
        string>? _bitmapCommands;

    internal IReadOnlyDictionary<
        EmulationControllerVisualControl,
        string>? BitmapCommands
    {
        get => _bitmapCommands;

        set
        {
            if (ReferenceEquals(_bitmapCommands, value))
                return;

            _bitmapCommands = value;

            RebuildBitmapElements();

            NotifyPresentationChanged();
        }
    }

    private IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>?
            _bitmapPhysicalBindings;

    internal IReadOnlyDictionary<
        EmulationControllerVisualControl,
        PeripheralControlBinding>?
            BitmapPhysicalBindings
    {
        get => _bitmapPhysicalBindings;

        set
        {
            if (ReferenceEquals(
                    _bitmapPhysicalBindings,
                    value))
            {
                return;
            }

            _bitmapPhysicalBindings = value;

            RebuildBitmapElements();

            NotifyPresentationChanged();
        }
    }

    private void LoadBitmapArtwork()
    {
        if (!PeripheralArtworkResolver.TryGetBitmap(
                _peripheralId,
                out var profile))
        {
            return;
        }

        _bitmapProfile = profile;

        RebuildBitmapElements();

        RebuildBitmapAnalogSticks();

        InvalidateVisual();
    }

    private void ReleaseBitmapArtwork()
    {
        _bitmapProfile = null;

        _bitmapAnalogSticks = [];
    }

    private void RebuildBitmapElements()
    {
        if (_bitmapProfile is null)
            return;

        _hoveredTarget = null;

        Cursor = null;

        if (_mode == PeripheralVisualizationMode.Physical)
        {
            _commandGeometries =
                _bitmapPhysicalBindings is not null

                    ? PeripheralBitmapGeometryBuilder.BuildPhysical(
                        _bitmapProfile.Zones,
                        _bitmapPhysicalBindings)

                    : [];

            return;
        }

        _commandGeometries =
            _bitmapCommands is not null

                ? PeripheralBitmapGeometryBuilder.Build(
                    _bitmapProfile.Zones,
                    _bitmapCommands,
                    _controlBindings)

                : [];
    }

    private Rect GetBitmapBounds()
    {
        if (_bitmapProfile?.Artwork is not { } artwork
            || ActualWidth <= 0
            || ActualHeight <= 0
            || artwork.Width <= 0
            || artwork.Height <= 0)
        {
            return Rect.Empty;
        }

        double scale = Math.Min(
            ActualWidth / artwork.Width,
            ActualHeight / artwork.Height);

        double width = artwork.Width * scale;
        double height = artwork.Height * scale;

        return new Rect(
            (ActualWidth - width) / 2,
            (ActualHeight - height) / 2,
            width,
            height);
    }

    private Matrix GetBitmapTransform()
    {
        var bounds = GetBitmapBounds();

        if (bounds.IsEmpty)
            return Matrix.Identity;

        return new Matrix(
            bounds.Width / PercentExtent,
            0,
            0,
            bounds.Height / PercentExtent,
            bounds.X,
            bounds.Y);
    }

    private void DrawBitmapArtwork(
        DrawingContext drawingContext)
    {
        if (_bitmapProfile is null)
            return;

        var bounds = GetBitmapBounds();

        if (bounds.IsEmpty)
            return;

        drawingContext.DrawImage(
            _bitmapProfile.Artwork,
            bounds);

        DrawArtworkInteractions(drawingContext);

        DrawBitmapAnalogSticks(drawingContext);
    }
}
