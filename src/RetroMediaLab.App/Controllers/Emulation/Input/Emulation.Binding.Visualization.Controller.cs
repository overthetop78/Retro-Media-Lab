using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.App.Constants.Emulation;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.Emulation.Windows;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Emulation;
using System.Windows.Threading;

namespace RetroMediaLab.App.Controllers.Emulation.Input;

internal sealed class EmulationBindingVisualizationController
{
    private static readonly TimeSpan PollingInterval =
        TimeSpan.FromMilliseconds(EmulationInputSettingsConstants.VisualizationPollingMilliseconds);

    private readonly InputBindingEditor _bindings;
    private readonly ControllerVisualizer _visualizer;
    private readonly DispatcherTimer _timer;

    internal EmulationBindingVisualizationController(
        InputBindingEditor bindings,
        ControllerVisualizer visualizer)
    {
        _bindings = bindings;
        _visualizer = visualizer;

        _timer = new DispatcherTimer(
            PollingInterval,
            DispatcherPriority.Input,
            Update,
            bindings.Dispatcher);

        _timer.Stop();
    }

    internal void Start()
    {
        Update(this, EventArgs.Empty);
        _timer.Start();
    }

    internal void Stop()
    {
        _timer.Stop();

        _visualizer.SvgState =
            PeripheralSvgState.Empty;
    }

    private void Update(
        object? sender,
        EventArgs args)
    {
        if (!_visualizer.IsVisible)
            return;

        var physical =
            WindowsEmulationInputReader.ReadPhysicalInput();

        var snapshot = EmulationInputSnapshot.Empty with
        {
            Keys = physical.Keys,
            Pointer = physical.Pointer,
            Pointers = physical.Pointers,
            Controllers = physical.Controllers
        };

        var mouse =
            EmulationSdk.InputProcessing.PhysicalMouse(
                snapshot);

        var values = new Dictionary<string, float>(
            _bindings.Rows.Count,
            StringComparer.Ordinal);

        foreach (var row in _bindings.Rows)
        {
            values[row.Id] =
                string.IsNullOrWhiteSpace(row.Binding)
                    ? 0f
                    : EmulationSdk.InputProcessing
                        .InputSourcePressure(
                            row.Binding,
                            EmulationControllerState.Empty,
                            snapshot.Controllers,
                            snapshot.Keys,
                            mouse);
        }

        _visualizer.SvgState =
            new PeripheralSvgState
            {
                CommandValues = values
            };
    }
}
