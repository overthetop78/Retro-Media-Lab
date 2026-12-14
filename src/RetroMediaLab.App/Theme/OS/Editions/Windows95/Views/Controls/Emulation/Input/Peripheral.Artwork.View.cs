using System.Windows;
using System.Windows.Controls;
using RetroMediaLab.App.Controllers.Emulation.Input;
using RetroMediaLab.App.Theme.Common;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Theme.OS.Editions.Windows95.Views;

internal sealed class PeripheralArtworkView : UserControl, IDisposable
{
    private readonly ControllerVisualizer _source;
    private readonly ControllerVisualizer _visualizer = new() { ClipToBounds = true };
    private readonly EmulationPeripheralPreviewController _previewController;
    private readonly InputBindingEditor _editor;
    private readonly ThemeBindingScope _bindings = new();
    private bool _disposed;

    internal PeripheralArtworkView(ControllerVisualizer source, InputBindingEditor editor)
    {
        _source = source;
        _editor = editor;
        _previewController = new EmulationPeripheralPreviewController(editor, _visualizer);
        try
        {
            Content = _visualizer;
            _source.PresentationChanged += SourceChanged;
            _visualizer.CommandClicked += CommandClicked;
            _bindings.OneWay(source, VisibilityProperty, this, VisibilityProperty);
            _bindings.OneWay(source, IsEnabledProperty, this, IsEnabledProperty);
            SourceChanged(this, EventArgs.Empty);
        }
        catch { Dispose(); throw; }
    }

    private void SourceChanged(
        object? sender,
        EventArgs args)
    {
        if (_disposed)
            return;

        _visualizer.Mode =
            _source.Mode;

        _visualizer.PeripheralId =
            _source.PeripheralId;

        _visualizer.ControlBindings =
            _source.ControlBindings;

        _visualizer.BitmapCommands =
            _source.BitmapCommands;

        _visualizer.BitmapPhysicalBindings =
            _source.BitmapPhysicalBindings;

        _visualizer.SvgState =
            _source.SvgState;
    }
    private void CommandClicked(string commandId) { if (!_disposed) _editor.SelectBinding(commandId); }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _previewController.Dispose(); }
        finally
        {
            try { _bindings.Dispose(); }
            finally
            {
                _source.PresentationChanged -= SourceChanged;
                _visualizer.CommandClicked -= CommandClicked;
                try { _visualizer.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent)); }
                finally
                {
                    _visualizer.BitmapCommands = null;
                    _visualizer.BitmapPhysicalBindings = null;
                    _visualizer.ControlBindings = [];
                    _visualizer.PeripheralId = null;
                    _visualizer.SvgState = PeripheralSvgState.Empty;
                }
                Content = null; Resources.Clear();
            }
        }
    }
}
