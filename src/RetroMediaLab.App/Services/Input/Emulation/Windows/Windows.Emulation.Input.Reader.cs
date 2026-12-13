using RetroMediaLab.App.Contracts.Input.Emulation;
using RetroMediaLab.App.Contracts.Services.Input;
using RetroMediaLab.App.Functions.Input.Controllers;
using RetroMediaLab.App.Presenters.Input;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Input.Emulation.Windows;

internal static class WindowsEmulationInputReader
{
    internal static IReadOnlyList<GameInputKind>
        RegisteredDeviceCallbackFilters
        => GameInputDeviceMonitor.RegisteredDeviceCallbackFilters;

    internal static IReadOnlyList<GameInputKind>
        RegisteredControllerRefreshFilters
        => GameInputDeviceMonitor.RegisteredControllerRefreshFilters;

    internal static bool InitializationFailed
        => GameInputDeviceMonitor.InitializationFailed;

    internal static string LastReadDiagnostic
        => GameInputDiagnosticPresenter.Format(
            GameInputDeviceMonitor.LastReadDiagnostic);

    internal static string LastDetailedReadDiagnostic
        => GameInputDiagnosticPresenter.Format(
            GameInputDeviceMonitor.LastDetailedReadDiagnostic);

    internal static string LastCallbackDiagnostic
        => GameInputDiagnosticPresenter.Format(
            GameInputDeviceMonitor.LastCallbackDiagnostic);

    internal static string LastEnumerationDiagnostic
        => GameInputDiagnosticPresenter.Format(
            GameInputDeviceMonitor.LastEnumerationDiagnostic);

    internal static string RawEnumerationDiagnostic
        => GameInputDeviceMonitor.RawEnumerationDiagnostic;

    internal static string DeviceCallbackTrace
        => GameInputDeviceMonitor.DeviceCallbackTrace;

    internal static void StartMonitoring()
        => WindowsInputAcquisition.StartMonitoring();

    internal static void StopMonitoring()
    {
        try
        {
            WindowsInputAcquisition.StopMonitoring();
        }
        catch (TimeoutException exception)
            when (exception.Message ==
                  GameInputDiagnosticCodes.WorkerStopTimeout)
        {
            throw new TimeoutException(
                GameInputDiagnosticPresenter.Format(
                    GameInputDiagnosticEntry.Create(
                        GameInputDiagnosticCodes.WorkerStopTimeout)),
                exception);
        }
    }

    internal static IReadOnlyList<GameInputDeviceDescriptor>
        GetConnectedControllerDetailsCached()
        => WindowsInputAcquisition.GetConnectedDevicesCached();

    internal static IReadOnlyList<GameInputDeviceDescriptor>
        GetConnectedControllerDetails()
        => WindowsInputAcquisition.GetConnectedDevices();

    internal static IReadOnlyList<GameControllerDevice>
        GetConnectedDevices()
        => WindowsInputAcquisition.GetConnectedDevices()
            .Select(device => new GameControllerDevice(
                device.Id,
                device.ProductName))
            .ToArray();

    internal static IReadOnlyList<EmulationControllerState>
        ReadAll()
    {
        var snapshot =
            WindowsInputAcquisition.ReadControllers();

        return MapControllers(snapshot);
    }

    private static IReadOnlyList<EmulationControllerState>
        MapControllers(WindowsControllerSnapshot snapshot)
        => snapshot.GameInputControllers
            .Select(GameInputEmulationStateMapper.Map)
            .Concat(
                snapshot.RawControllers
                    .Select(RawGameControllerEmulationMapper.Map))
            .Select(
                EmulationControllerCalibrationFunctions
                    .ApplyConfigured)
            .ToArray();

    internal static GameInputLiveState ReadDetailedState(
        string deviceId)
        => EmulationControllerCalibrationFunctions
            .ApplyConfigured(
                WindowsInputAcquisition
                    .ReadDetailedState(deviceId));

    internal static IReadOnlyList<GameInputLiveState>
        ReadAllDetailedStates()
        => WindowsInputAcquisition
            .ReadAllDetailedStates()
            .Select(
                EmulationControllerCalibrationFunctions
                    .ApplyConfigured)
            .ToArray();

    internal static string? GetControllerName(
        string deviceId)
        => WindowsInputAcquisition.GetControllerName(deviceId);

    internal static void RefreshConnectedDevices()
        => WindowsInputAcquisition.RefreshConnectedDevices();

    internal static void SetFocusPolicyForDiagnostics(
        GameInputFocusPolicy policy)
        => GameInputDeviceMonitor
            .SetFocusPolicyForDiagnostics(policy);

    internal static bool SetRumble(
        string deviceId,
        float lowFrequency,
        float highFrequency,
        float leftTrigger,
        float rightTrigger)
        => WindowsInputAcquisition.SetRumble(
            deviceId,
            lowFrequency,
            highFrequency,
            leftTrigger,
            rightTrigger);

    internal static EmulationHostInputState ReadPhysicalInput()
    {
        var snapshot =
            WindowsInputAcquisition.ReadPhysicalInput();

        var controllers = MapControllers(
            new WindowsControllerSnapshot(
                snapshot.GameInputControllers,
                snapshot.RawControllers));

        return WindowsEmulationInputMapper.Map(
            snapshot,
            controllers);
    }

    internal static EmulationControllerState MapGamepad(
        string deviceId,
        GameInputGamepadState gamepad)
        => GameInputEmulationStateMapper.MapGamepad(
            deviceId,
            gamepad,
            GameInputDeviceMonitor.GetSystemButtons(deviceId));
}
