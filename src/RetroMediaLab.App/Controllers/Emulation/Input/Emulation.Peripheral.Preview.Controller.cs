using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.App.Constants.Emulation;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.Emulation.Windows;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Emulation;
using System.Windows;
using System.Windows.Threading;

namespace RetroMediaLab.App.Controllers.Emulation.Input;

internal sealed class EmulationPeripheralPreviewController
    : IDisposable
{
    private static readonly TimeSpan PollingInterval =
        TimeSpan.FromMilliseconds(
            EmulationInputSettingsConstants
                .VisualizationPollingMilliseconds);

    private readonly InputBindingEditor _bindings;

    private readonly ControllerVisualizer _visualizer;

    private readonly DispatcherTimer _timer;

    private readonly Func<int> _getDeadZonePercent;
    private readonly Func<string?> _getPhysicalDeviceId;
    private readonly int _portIndex;

    private bool _disposed;

    internal EmulationPeripheralPreviewController(
        InputBindingEditor bindings,
        ControllerVisualizer visualizer,
        Func<int>? getDeadZonePercent = null,
        Func<string?>? getPhysicalDeviceId = null,
        int portIndex = -1)
    {
        _bindings = bindings;
        _visualizer = visualizer;
        _getDeadZonePercent = getDeadZonePercent ?? (() => 0);
        _getPhysicalDeviceId = getPhysicalDeviceId ?? (() => null);
        _portIndex = portIndex;

        _timer = new DispatcherTimer(
            DispatcherPriority.Input,
            bindings.Dispatcher)
        {
            Interval = PollingInterval
        };

        _timer.Tick += Update;
        _bindings.BindingsChanged += OnBindingsChanged;

        _visualizer.Loaded += OnLoaded;
        _visualizer.Unloaded += OnUnloaded;
        _visualizer.IsVisibleChanged += OnVisibilityChanged;
        _visualizer.PresentationChanged += OnPresentationChanged;

        RefreshMonitoring();
    }

    private void OnBindingsChanged(object? sender, EventArgs args)
    {
        if (_disposed)
            return;

        _visualizer.SvgState = PeripheralSvgState.Empty;
        RefreshMonitoring();
    }

    private static float NormalizeCommandPressure(float value)
        => float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;

    private bool CanMonitor =>
        !_disposed
        && _visualizer.IsLoaded
        && _visualizer.IsVisible
        && _visualizer.HasArtwork;

    private void OnLoaded(
        object sender,
        RoutedEventArgs args)
        => RefreshMonitoring();

    private void OnUnloaded(
        object sender,
        RoutedEventArgs args)
        => Stop();

    private void OnVisibilityChanged(
        object sender,
        DependencyPropertyChangedEventArgs args)
        => RefreshMonitoring();

    private void OnPresentationChanged(
        object? sender,
        EventArgs args)
        => RefreshMonitoring();

    private void RefreshMonitoring()
    {
        if (CanMonitor)
        {
            if (!_timer.IsEnabled)
                _timer.Start();

            return;
        }

        Stop();
    }

    private void Stop()
    {
        _timer.Stop();

        _visualizer.SvgState =
            PeripheralSvgState.Empty;
    }

    private void Update(
        object? sender,
        EventArgs args)
    {
        if (!CanMonitor)
        {
            Stop();
            return;
        }

        var physical =
            WindowsEmulationInputReader.ReadPhysicalInput();

        var snapshot = EmulationInputSnapshot.Empty with
        {
            Keys = physical.Keys,
            Pointer = physical.Pointer,
            Pointers = physical.Pointers,
            Controllers = physical.Controllers
        };

        int deadZone = Math.Clamp(_getDeadZonePercent(), 0, 100);
        var controller = EmulationSdk.InputProcessing.ResolveController(
            _getPhysicalDeviceId(), snapshot.Controllers, _portIndex);

        var values = new Dictionary<string, float>(
            _bindings.Rows.Count,
            StringComparer.Ordinal);

        foreach (var row in _bindings.Rows)
        {
            if (string.IsNullOrWhiteSpace(row.Binding))
            {
                values[row.Id] = 0f;
                continue;
            }

            var source = EmulationSdk.InputProcessing.ResolveSourceController(
                row.Binding, snapshot.Controllers, controller);
            float value = EmulationSdk.InputProcessing.MappedInputMagnitude(
                row.Binding, source, snapshot, deadZone);
            values[row.Id] = NormalizeCommandPressure(value);
        }

        _visualizer.SvgState =
            new PeripheralSvgState
            {
                CommandValues = values
            };
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _visualizer.Loaded -= OnLoaded;
        _visualizer.Unloaded -= OnUnloaded;
        _visualizer.IsVisibleChanged -= OnVisibilityChanged;
        _visualizer.PresentationChanged -= OnPresentationChanged;

        _timer.Tick -= Update;
        _bindings.BindingsChanged -= OnBindingsChanged;

        Stop();
    }
}
