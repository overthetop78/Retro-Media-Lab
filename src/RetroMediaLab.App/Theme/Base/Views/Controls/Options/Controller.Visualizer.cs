using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Svg.Skia;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
    : FrameworkElement
{
    private string? _peripheralId;

    private PeripheralHardwareDefinition?
        _peripheralDefinition;

    private PeripheralSvgLayout? _layout;

    private SKSvg? _svg;

    private ImageSource? _artwork;

    private int _renderedWidth;
    private int _renderedHeight;

    private PeripheralSvgState _state =
        PeripheralSvgState.Empty;

    private IReadOnlyList<PeripheralControlBinding>
        _controlBindings = [];

    private IReadOnlyList<PeripheralSvgCommand>
        _commands = [];

    private PeripheralVisualizationMode _mode;

    internal PeripheralVisualizationMode Mode
    {
        get => _mode;

        set
        {
            if (_mode == value)
                return;

            _mode = value;

            _state = PeripheralSvgState.Empty;

            _hoveredTarget = null;

            Cursor = null;

            RebuildCommands();

            NotifyPresentationChanged();
        }
    }

    private PeripheralSvgTarget? _hoveredTarget;

    public ControllerVisualizer()
    {
        Focusable = true;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    internal event EventHandler? PresentationChanged;

    internal event Action<string>? CommandClicked;

    internal string? PeripheralId
    {
        get => _peripheralId;

        set
        {
            if (string.Equals(
                    _peripheralId,
                    value,
                    StringComparison.Ordinal))
            {
                return;
            }

            ReleaseArtwork();

            _peripheralId = value;

            _peripheralDefinition =
                value is not null
                && PeripheralHardwareCatalog.TryGet(
                    value,
                    out var definition)
                        ? definition
                        : null;

            _layout =
                PeripheralSvgLayoutResolver.Resolve(value);

            _state = PeripheralSvgState.Empty;

            _hoveredTarget = null;

            Cursor = null;

            RebuildCommands();

            if (IsLoaded)
                LoadArtwork();

            NotifyPresentationChanged();
        }
    }

    internal PeripheralHardwareDefinition?
        PeripheralDefinition => _peripheralDefinition;

    internal PeripheralSvgState SvgState
    {
        get => _state;

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (PeripheralSvgStateComparison.AreEqual(_state, value))
                return;

            _state = value;

            UpdateAnimations();

            NotifyPresentationChanged();
        }
    }

    internal IReadOnlyList<PeripheralControlBinding>
        ControlBindings
    {
        get => _controlBindings;

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (ReferenceEquals(
                    _controlBindings,
                    value))
            {
                return;
            }

            _controlBindings = value;

            _hoveredTarget = null;

            Cursor = null;

            RebuildCommands();

            NotifyPresentationChanged();
        }
    }

    internal string? HoveredCommandId => _hoveredTarget?.CommandId;
    internal PeripheralSvgTarget? HoveredTarget => _hoveredTarget;


    internal bool HasArtwork =>
        CurrentPicture is not null
        || _bitmapProfile is not null;

    private void OnLoaded(
        object sender,
        RoutedEventArgs args)
    {
        LoadArtwork();

        NotifyPresentationChanged();
    }

    private void OnUnloaded(
        object sender,
        RoutedEventArgs args)
    {
        ReleaseArtwork();

        _hoveredTarget = null;

        Cursor = null;
    }

    private void LoadArtwork()
    {
        if (HasArtwork)
            return;

        bool initialized = false;

        try
        {
            if (_layout is not null)
            {
                _svg = PeripheralSvgLoader.Load(_layout);
            }

            if (_svg?.Picture is not null)
            {
                RebuildSvgElements();

                InitializeAnimations();
            }
            else
            {
                _svg?.Dispose();
                _svg = null;

                LoadBitmapArtwork();
            }

            InvalidateArtwork();

            initialized = true;
        }
        finally
        {
            if (!initialized)
                ReleaseArtwork();
        }
    }

    private void ReleaseArtwork()
    {
        try
        {
            ReleaseAnimations();
        }
        finally
        {
            try
            {
                ReleaseSvgElements();

                ReleaseBitmapArtwork();
            }
            finally
            {
                try
                {
                    _svg?.Dispose();
                }
                finally
                {
                    _svg = null;

                    InvalidateArtwork();
                }
            }
        }
    }

    private void InvalidateArtwork()
    {
        _artwork = null;

        _renderedWidth = 0;
        _renderedHeight = 0;

        InvalidateVisual();
    }

    private void RebuildCommands()
    {
        ReleaseAnimations();

        _commands = [];

        if (_layout is not null)
        {
            var interactions =
                PeripheralSvgInteractionBuilder.Build(
                    _layout.Definition);

            if (_mode ==
                PeripheralVisualizationMode.Emulated)
            {
                _commands =
                    PeripheralSvgCommandBuilder.Build(
                        interactions,
                        _controlBindings);
            }
            else
            {
                _commands = interactions
                    .Select(interaction =>
                        new PeripheralSvgCommand(
                            interaction.ControlId,
                            interaction))
                    .ToArray();
            }
        }

        if (_bitmapProfile is not null)
        {
            RebuildBitmapElements();
        }
        else
        {
            RebuildSvgElements();

            if (_svg is not null)
                InitializeAnimations();
        }

        InvalidateArtwork();

    }

    private void NotifyPresentationChanged()
    {
        InvalidateVisual();

        PresentationChanged?.Invoke(
            this,
            EventArgs.Empty);
    }

    protected override void OnRender(
        DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (ActualWidth <= 0
            || ActualHeight <= 0)
        {
            return;
        }

        if (_bitmapProfile is not null)
        {
            DrawBitmapArtwork(drawingContext);

            return;
        }

        if (CurrentPicture is null)
            return;

        EnsureArtwork();

        if (_artwork is null)
            return;

        drawingContext.DrawImage(
            _artwork,
            new Rect(
                0,
                0,
                ActualWidth,
                ActualHeight));

        DrawArtworkInteractions(drawingContext);
    }

    private void EnsureArtwork()
    {
        var svg = CurrentArtwork;

        if (svg is null)
            return;

        var dpi = VisualTreeHelper.GetDpi(this);

        int width = Math.Max(
            1,
            (int)Math.Ceiling(
                ActualWidth * dpi.DpiScaleX));

        int height = Math.Max(
            1,
            (int)Math.Ceiling(
                ActualHeight * dpi.DpiScaleY));

        if (_artwork is not null
            && width == _renderedWidth
            && height == _renderedHeight)
        {
            return;
        }

        _artwork = PeripheralSvgRenderer.Render(
            svg,
            width,
            height);

        _renderedWidth = width;
        _renderedHeight = height;
    }

    protected override void OnRenderSizeChanged(
        SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);

        InvalidateArtwork();
    }

    protected override void OnMouseMove(
        MouseEventArgs e)
    {
        base.OnMouseMove(e);

        SetHoveredTarget(
            HitTestArtworkCommand(
                e.GetPosition(this)));
    }

    protected override void OnMouseLeave(
        MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        SetHoveredTarget(null);
    }

    protected override void OnMouseLeftButtonDown(
        MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (_mode !=
            PeripheralVisualizationMode.Emulated)
        {
            return;
        }

        var target = HitTestArtworkCommand(
            e.GetPosition(this));

        if (target is null)
            return;

        e.Handled = true;

        Focus();

        CommandClicked?.Invoke(
            target.Value.CommandId);
    }

    private void SetHoveredTarget(
        PeripheralSvgTarget? target)
    {
        if (_hoveredTarget == target)
            return;

        _hoveredTarget = target;

        Cursor = target is not null
            && _mode ==
                PeripheralVisualizationMode.Emulated

                    ? Cursors.Hand

                    : null;

        InvalidateVisual();
    }

}
