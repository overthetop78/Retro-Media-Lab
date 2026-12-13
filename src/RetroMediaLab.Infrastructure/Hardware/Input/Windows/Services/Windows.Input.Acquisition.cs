using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows;

internal static partial class WindowsInputAcquisition
{
    internal static void StartMonitoring()
    {
        InvokeRawController(
            RawGameControllerFallback.StartMonitoring);

        GameInputDeviceMonitor.StartMonitoring();
    }

    internal static void StopMonitoring()
    {
        try
        {
            RawGameControllerFallback.StopMonitoring();
        }
        finally
        {
            GameInputDeviceMonitor.StopMonitoring();
        }
    }

    internal static IReadOnlyList<GameInputDeviceDescriptor>
        GetConnectedDevicesCached()
        => RawGameControllerFallback.MergeDescriptors(
            GameInputDeviceMonitor
                .GetConnectedControllerDetailsCached());

    internal static IReadOnlyList<GameInputDeviceDescriptor>
        GetConnectedDevices()
        => RawGameControllerFallback.MergeDescriptors(
            GameInputDeviceMonitor
                .GetConnectedControllerDetails());

    internal static WindowsControllerSnapshot ReadControllers()
    {
        var snapshot =
            GameInputDeviceMonitor.ReadControllerSnapshot();

        return new WindowsControllerSnapshot(
            snapshot.States,
            RawGameControllerFallback.ReadAll(
                snapshot.Descriptors));
    }

    internal static GameInputLiveState ReadDetailedState(
        string deviceId)
    {
        var state =
            GameInputDeviceMonitor.ReadDetailedState(deviceId);

        if (state is not null)
            return state;

        return RawGameControllerFallback.TryReadDetailed(
            deviceId,
            out var raw)
                ? raw
                : GameInputLiveState.Empty(deviceId);
    }

    internal static IReadOnlyList<GameInputLiveState>
        ReadAllDetailedStates()
    {
        var snapshot =
            GameInputDeviceMonitor.ReadAllDetailedStates();

        var result = snapshot.States.ToList();

        foreach (var descriptor in
            RawGameControllerFallback.MergeDescriptors(
                snapshot.Descriptors))
        {
            if (result.Any(state =>
                string.Equals(
                    state.DeviceId,
                    descriptor.Id,
                    StringComparison.OrdinalIgnoreCase)))
                continue;

            if (RawGameControllerFallback.TryReadDetailed(
                    descriptor.Id,
                    out var raw))
            {
                result.Add(raw);
            }
        }

        return result;
    }

    internal static string? GetControllerName(
        string deviceId)
        => GameInputDeviceMonitor.GetControllerName(deviceId)
           ?? RawGameControllerFallback.GetName(deviceId);

    internal static void RefreshConnectedDevices()
    {
        InvokeRawController(
            RawGameControllerFallback.Refresh);

        GameInputDeviceMonitor.RefreshConnectedDevices();
    }

    internal static bool SetRumble(
        string deviceId,
        float lowFrequency,
        float highFrequency,
        float leftTrigger,
        float rightTrigger)
        => GameInputDeviceMonitor.SetRumble(
            deviceId,
            lowFrequency,
            highFrequency,
            leftTrigger,
            rightTrigger);

    internal static WindowsPhysicalInputState ReadPhysicalInput()
    {
        var snapshot =
            GameInputDeviceMonitor.ReadPhysicalInput();

        return new WindowsPhysicalInputState(
            snapshot.Keys,
            snapshot.Mice,
            snapshot.Controllers,
            RawGameControllerFallback.ReadAll(
                snapshot.ControllerDescriptors));
    }
}
