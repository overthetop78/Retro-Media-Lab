using RetroMediaLab.App.Functions.Input.Controllers;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;
using System.Windows;
using RetroMediaLab.App.Presenters.Input;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Contracts.Services.Input;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Input.GameInput;

internal static class GameInputControllerReader
{
    internal static IReadOnlyList<GameInputKind> RegisteredDeviceCallbackFilters => GameInputDeviceMonitor.RegisteredDeviceCallbackFilters;
    internal static IReadOnlyList<GameInputKind> RegisteredControllerRefreshFilters => GameInputDeviceMonitor.RegisteredControllerRefreshFilters;
    internal static bool InitializationFailed => GameInputDeviceMonitor.InitializationFailed;
    internal static string LastReadDiagnostic => GameInputDiagnosticPresenter.Format(GameInputDeviceMonitor.LastReadDiagnostic);
    internal static string LastDetailedReadDiagnostic => GameInputDiagnosticPresenter.Format(GameInputDeviceMonitor.LastDetailedReadDiagnostic);
    internal static string LastCallbackDiagnostic => GameInputDiagnosticPresenter.Format(GameInputDeviceMonitor.LastCallbackDiagnostic);
    internal static string LastEnumerationDiagnostic => GameInputDiagnosticPresenter.Format(GameInputDeviceMonitor.LastEnumerationDiagnostic);
    internal static string RawEnumerationDiagnostic => GameInputDeviceMonitor.RawEnumerationDiagnostic;
    internal static string DeviceCallbackTrace => GameInputDeviceMonitor.DeviceCallbackTrace;

    internal static void StartMonitoring()
    {
        OnRawControllerThread(RawGameControllerFallback.StartMonitoring);
        GameInputDeviceMonitor.StartMonitoring();
    }

    internal static void StopMonitoring()
    {
        try
        {
            try { RawGameControllerFallback.StopMonitoring(); }
            finally { GameInputDeviceMonitor.StopMonitoring(); }
        }
        catch (TimeoutException exception) when (exception.Message == GameInputDiagnosticCodes.WorkerStopTimeout)
        {
            throw new TimeoutException(GameInputDiagnosticPresenter.Format(
                GameInputDiagnosticEntry.Create(GameInputDiagnosticCodes.WorkerStopTimeout)), exception);
        }
    }

    internal static IReadOnlyList<GameInputDeviceDescriptor> GetConnectedControllerDetailsCached()
        => RawGameControllerFallback.MergeDescriptors(GameInputDeviceMonitor.GetConnectedControllerDetailsCached());

    internal static IReadOnlyList<EmulationControllerState> ReadAll()
    {
        var snapshot = GameInputDeviceMonitor.ReadControllerSnapshot();
        return snapshot.States.Select(GameInputEmulationStateMapper.Map)
            .Concat(RawGameControllerFallback.ReadAll(snapshot.Descriptors).Select(RawGameControllerEmulationMapper.Map))
            .Select(EmulationControllerCalibrationFunctions.ApplyConfigured).ToArray();
    }

    internal static IReadOnlyList<GameControllerDevice> GetConnectedDevices()
        => GetConnectedControllerDetails().Select(device => new GameControllerDevice(device.Id, device.ProductName)).ToArray();

    internal static IReadOnlyList<GameInputDeviceDescriptor> GetConnectedControllerDetails()
        => RawGameControllerFallback.MergeDescriptors(GameInputDeviceMonitor.GetConnectedControllerDetails());

    internal static GameInputLiveState ReadDetailedState(string deviceId)
    {
        var state = GameInputDeviceMonitor.ReadDetailedState(deviceId)
            ?? (RawGameControllerFallback.TryReadDetailed(deviceId, out var raw) ? raw : GameInputLiveState.Empty(deviceId));
        return EmulationControllerCalibrationFunctions.ApplyConfigured(state);
    }

    internal static IReadOnlyList<GameInputLiveState> ReadAllDetailedStates()
    {
        var snapshot = GameInputDeviceMonitor.ReadAllDetailedStates();
        var result = snapshot.States.ToList();
        foreach (var descriptor in RawGameControllerFallback.MergeDescriptors(snapshot.Descriptors))
        {
            if (result.Any(state => string.Equals(state.DeviceId, descriptor.Id, StringComparison.OrdinalIgnoreCase))) continue;
            if (RawGameControllerFallback.TryReadDetailed(descriptor.Id, out var raw)) result.Add(raw);
        }
        return result.Select(EmulationControllerCalibrationFunctions.ApplyConfigured).ToArray();
    }

    internal static string? GetControllerName(string deviceId)
        => GameInputDeviceMonitor.GetControllerName(deviceId) ?? RawGameControllerFallback.GetName(deviceId);

    internal static void RefreshConnectedDevices()
    {
        OnRawControllerThread(RawGameControllerFallback.Refresh);
        GameInputDeviceMonitor.RefreshConnectedDevices();
    }

    internal static void SetFocusPolicyForDiagnostics(GameInputFocusPolicy policy) => GameInputDeviceMonitor.SetFocusPolicyForDiagnostics(policy);
    internal static bool SetRumble(string deviceId, float lowFrequency, float highFrequency, float leftTrigger, float rightTrigger)
        => GameInputDeviceMonitor.SetRumble(deviceId, lowFrequency, highFrequency, leftTrigger, rightTrigger);

    internal static GameInputPhysicalState ReadPhysicalInput()
    {
        var snapshot = GameInputDeviceMonitor.ReadPhysicalInput();
        var controllers = snapshot.Controllers.Select(GameInputEmulationStateMapper.Map)
            .Concat(RawGameControllerFallback.ReadAll(snapshot.ControllerDescriptors).Select(RawGameControllerEmulationMapper.Map))
            .Select(EmulationControllerCalibrationFunctions.ApplyConfigured).ToArray();
        return GameInputEmulationInputReader.Read(snapshot, controllers);
    }

    internal static EmulationControllerState MapGamepad(string deviceId, GameInputGamepadState gamepad)
        => GameInputEmulationStateMapper.MapGamepad(deviceId, gamepad, GameInputDeviceMonitor.GetSystemButtons(deviceId));

    private static void OnRawControllerThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess()) dispatcher.Invoke(action);
        else action();
    }
}
