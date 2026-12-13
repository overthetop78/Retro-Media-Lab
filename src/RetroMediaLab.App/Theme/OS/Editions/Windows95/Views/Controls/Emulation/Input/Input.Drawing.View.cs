using System.Windows;
using System.Windows.Controls;
using RetroMediaLab.App.Controllers.Emulation.Input;
using RetroMediaLab.App.Theme.Common;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Theme.OS.Editions.Windows95.Views;

internal sealed class InputDrawingView : UserControl, IDisposable
{
    private readonly ControllerVisualizer source;
    private readonly ControllerVisualizer drawing = new() { ClipToBounds = true };
    private readonly EmulationBindingVisualizationController visualization;
    private readonly Action<string> capture;
    private readonly ThemeBindingScope bindings = new();
    private bool disposed;

    internal InputDrawingView(ControllerVisualizer source, InputBindingEditor editor,
        Action<string> capture)
    {
        this.source = source;
        this.capture = capture;
        visualization = new EmulationBindingVisualizationController(editor, drawing);
        try
        {
            Content = drawing;
            source.PresentationChanged += SourceChanged;
            drawing.CommandClicked += ZoneClicked;
            Loaded += LoadedView;
            Unloaded += UnloadedView;
            IsVisibleChanged += VisibilityChanged;
            bindings.OneWay(source, VisibilityProperty, this, VisibilityProperty);
            bindings.OneWay(source, IsEnabledProperty, this, IsEnabledProperty);
            SourceChanged(this, EventArgs.Empty);
        }
        catch { Dispose(); throw; }
    }

    private void SourceChanged(object? sender, EventArgs args)
    {
        if (disposed) return;
        drawing.Mode = source.Mode;
        drawing.PeripheralId = source.PeripheralId;
        drawing.ControlBindings = source.ControlBindings;
        drawing.SvgState = source.SvgState;
    }
    private void ZoneClicked(string control) { if (!disposed) capture(control); }
    private void LoadedView(object sender, RoutedEventArgs args) => UpdateMonitoring();
    private void UnloadedView(object sender, RoutedEventArgs args) => visualization.Stop();
    private void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs args) => UpdateMonitoring();
    private void UpdateMonitoring()
    {
        if (disposed) return;
        if (IsLoaded && IsVisible) visualization.Start();
        else visualization.Stop();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { visualization.Stop(); }
        finally
        {
            try { bindings.Dispose(); }
            finally
            {
                source.PresentationChanged -= SourceChanged;
                drawing.CommandClicked -= ZoneClicked;
                Loaded -= LoadedView;
                Unloaded -= UnloadedView;
                IsVisibleChanged -= VisibilityChanged;
                try { drawing.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent)); }
                finally
                {
                    drawing.ControlBindings = [];
                    drawing.PeripheralId = null;
                    drawing.SvgState = PeripheralSvgState.Empty;
                }
                Content = null; Resources.Clear();
            }
        }
    }
}
