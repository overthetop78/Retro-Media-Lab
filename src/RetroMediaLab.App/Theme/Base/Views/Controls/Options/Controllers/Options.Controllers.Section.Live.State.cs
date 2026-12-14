using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Presenters.Input;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Constants.Input.Controllers;

namespace RetroMediaLab.App.Views.Controls.Options;

public partial class OptionsControllersSection
{
    internal async Task RefreshLiveStateAsync()
    {
        var device = _selectedDevice;

        if (device is null)
        {
            ClearControls();

            Visualizer.SvgState =
                PeripheralSvgState.Empty;

            return;
        }

        if (_refreshingState)
            return;

        _refreshingState = true;

        int selectionVersion = _physicalSelectionVersion;

        try
        {
            var state = await Task.Run(
                () => _source.ReadState(device.Id));

            if (selectionVersion != _physicalSelectionVersion
                || _selectedDevice?.Id != device.Id)
            {
                return;
            }

            ApplyLiveState(state);
        }
        catch (Exception exception)
        {
            if (selectionVersion != _physicalSelectionVersion)
                return;

            Visualizer.SvgState =
                PeripheralSvgState.Empty;

            LogOnce(
                exception,
                ControllerStateDiagnostics.ReadingGameInputState);

            DetectionStatus.Text =
                LocExtension.Get(
                    "Controllers.ReadFailed");
        }
        finally
        {
            _refreshingState = false;
        }
    }

    private void RefreshLiveState()
    {
        var device = _selectedDevice;

        if (device is null)
        {
            ClearControls();

            Visualizer.SvgState =
                PeripheralSvgState.Empty;

            return;
        }

        if (_refreshingState)
            return;

        _refreshingState = true;

        try
        {
            var state = _source.ReadState(
                device.Id);

            if (_selectedDevice?.Id != device.Id)
                return;

            ApplyLiveState(state);
        }
        catch (Exception exception)
        {
            Visualizer.SvgState =
                PeripheralSvgState.Empty;

            LogOnce(
                exception,
                ControllerStateDiagnostics.ReadingGameInputState);
        }
        finally
        {
            _refreshingState = false;
        }
    }

    private void ApplyLiveState(
        GameInputLiveState state)
    {
        _lastState = state;

        Visualizer.SvgState =
            _physicalMapping is not null
            && Visualizer.IsVisible
            && Visualizer.HasArtwork

                ? new PeripheralSvgState
                {
                    PhysicalValues =
                        _physicalProjection.Project(
                            state,
                            _physicalMapping)
                }

                : PeripheralSvgState.Empty;

        _controlRows.Update(state);

        AnalogValuesList.ItemsSource =
            GameInputDescriptorPresenter.Analog(
                state);

        if (DetectionStatus.Text ==
            LocExtension.Get(
                "Controllers.ReadFailed"))
        {
            UpdateDetectionStatus();
        }

        _lastLoggedFailure = null;
    }

    private void RebuildControlLabels(
        GameInputLiveState state)
    {
        _controlRows.RefreshLabels(state);
    }

    private void ClearControls()
    {
        _controlRows.Clear();

        AnalogValuesList.ItemsSource =
            Array.Empty<ControllerAnalogRow>();
    }
}
