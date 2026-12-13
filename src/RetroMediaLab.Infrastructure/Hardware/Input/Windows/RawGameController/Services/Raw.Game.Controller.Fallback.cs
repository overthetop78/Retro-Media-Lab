using System.Globalization;
using NativeRawGameController = Windows.Gaming.Input.RawGameController;
using RetroMediaLab.Infrastructure.Hardware.Input.SDL;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using Windows.Gaming.Input;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;

internal static class RawGameControllerFallback
{
    private static readonly object Sync = new();
    private static IReadOnlyList<RawGameControllerDevice> _devices = [];
    private static bool _monitoring;

    internal static void StartMonitoring()
    {
        if (_monitoring) return;
        _monitoring = true;
        Refresh();
    }

    internal static void StopMonitoring()
    {
        if (!_monitoring) return;
        lock (Sync) _devices = [];
        _monitoring = false;
    }

    internal static void Refresh()
    {
        try
        {
            var devices = NativeRawGameController.RawGameControllers.Select((controller, index) => Describe(controller, index)).Where(device => device is not null).Cast<RawGameControllerDevice>()
                .OrderBy(device => device.Descriptor.ProductName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(device => device.Descriptor.Id, StringComparer.Ordinal)
                .ToArray();
            lock (Sync) _devices = DisambiguateDuplicateNames(devices);
        }
        catch
        {
            lock (Sync) _devices = [];
        }
    }

    private static IReadOnlyList<RawGameControllerDevice> DisambiguateDuplicateNames(IReadOnlyList<RawGameControllerDevice> devices)
    {
        var duplicates = devices.GroupBy(device => device.Descriptor.ProductName, StringComparer.CurrentCultureIgnoreCase).Where(group => group.Count() > 1)
            .ToDictionary(group => group.Key, group => group.OrderBy(device => device.Descriptor.Id, StringComparer.Ordinal).ToArray(), StringComparer.CurrentCultureIgnoreCase);
        if (duplicates.Count == 0) return devices;
        return devices.Select(device =>
        {
            if (!duplicates.TryGetValue(device.Descriptor.ProductName, out var group)) return device;
            var number = Array.IndexOf(group, device) + 1;
            return device with
            {
                Descriptor = device.Descriptor with
                {
                    ProductName = string.Format(CultureInfo.CurrentCulture, RawGameControllerConstants.DuplicateNameFormat, device.Descriptor.ProductName, number)
                }
            };
        }).ToArray();
    }

    internal static IReadOnlyList<GameInputDeviceDescriptor> MergeDescriptors(IReadOnlyList<GameInputDeviceDescriptor> gameInput)
    {
        var fallback = DistinctFallback(gameInput);
        return gameInput.Concat(fallback.Select(device => device.Descriptor)).OrderBy(device => device.ProductName, StringComparer.CurrentCultureIgnoreCase).ThenBy(device => device.Id, StringComparer.Ordinal).ToArray();
    }

    internal static IReadOnlyList<RawGameControllerState> ReadAll(IReadOnlyList<GameInputDeviceDescriptor> gameInput)
    {
        return DistinctFallback(gameInput).Select(ReadState).ToArray();
    }

    internal static bool TryReadDetailed(string deviceId, out GameInputLiveState state)
    {
        RawGameControllerDevice? device;
        lock (Sync)
            device = _devices.FirstOrDefault(item => string.Equals(item.Descriptor.Id, deviceId, StringComparison.OrdinalIgnoreCase));
        if (device is null)
        {
            state = GameInputLiveState.Empty(deviceId);
            return false;
        }
        state = ReadDetailed(device);
        return true;
    }

    internal static string? GetName(string deviceId)
    {
        lock (Sync)
            return _devices.FirstOrDefault(item => string.Equals(item.Descriptor.Id, deviceId, StringComparison.OrdinalIgnoreCase)) ?.Descriptor.ProductName;
    }

    private static IReadOnlyList<RawGameControllerDevice> DistinctFallback(IReadOnlyList<GameInputDeviceDescriptor> gameInput)
    {
        RawGameControllerDevice[] snapshot;
        lock (Sync) snapshot = _devices.ToArray();
        return DistinctFallback(gameInput, snapshot, device => device.Descriptor);
    }

    internal static IReadOnlyList<T> DistinctFallback<T>(IReadOnlyList<GameInputDeviceDescriptor> gameInput, IReadOnlyList<T> snapshot, Func<T, GameInputDeviceDescriptor> describe)
    {
        var remainingByVidPid = gameInput.Where(device => device.VendorId != 0 || device.ProductId != 0).GroupBy(device => (device.VendorId, device.ProductId)).ToDictionary(group => group.Key, group => group.Count());
        var remainingByName = gameInput.GroupBy(device => Normalize(device.ProductName), StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        var result = new List<T>();
        foreach (var device in snapshot)
        {
            var descriptor = describe(device);
            var vidPid = (descriptor.VendorId, descriptor.ProductId);
            if (vidPid != (0, 0) &&
                remainingByVidPid.TryGetValue(vidPid, out var sameVidPid) && sameVidPid > 0)
            {
                remainingByVidPid[vidPid] = sameVidPid - 1;
                DecrementName(remainingByName, descriptor.ProductName);
                continue;
            }
            var name = Normalize(descriptor.ProductName);
            if (remainingByName.TryGetValue(name, out var sameName) && sameName > 0)
            {
                remainingByName[name] = sameName - 1;
                continue;
            }
            result.Add(device);
        }
        return result;
    }

    private static void DecrementName(IDictionary<string, int> counts, string name)
    {
        var normalized = Normalize(name);
        if (counts.TryGetValue(normalized, out var count) && count > 0)
            counts[normalized] = count - 1;
    }

    private static string Normalize(string value) => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static RawGameControllerDevice? Describe(NativeRawGameController controller, int index)
    {
        var id = controller.NonRoamableId?.TrimEnd('\0');
        if (string.IsNullOrWhiteSpace(id))
            id = string.Format(CultureInfo.CurrentCulture, RawGameControllerConstants.DeviceIdFormat, controller.HardwareVendorId, controller.HardwareProductId, index);
        var database = SdlControllerDatabase.FindEntry(controller.HardwareVendorId, controller.HardwareProductId);
        var productName = GameInputDeviceNameCatalog.ResolveProductName(controller.HardwareVendorId, controller.HardwareProductId, controller.DisplayName, database?.Name, controller.DisplayName);
        var controls = Enumerable.Range(0, controller.AxisCount).Select(axis => new GameInputControlDescriptor(GameInputControlType.Axis, axis, GameInputLabel.None))
            .Concat(Enumerable.Range(0, controller.ButtonCount).Select(button => new GameInputControlDescriptor(GameInputControlType.Button, button, GameInputLabel.None)))
            .Concat(Enumerable.Range(0, controller.SwitchCount).Select(item => new GameInputControlDescriptor(GameInputControlType.Switch, item, GameInputLabel.None, GameInputSwitchKind.EightWay)))
            .ToArray();
        var supported = GameInputKind.Controller;
        var deviceId = RawGameControllerConstants.DeviceIdPrefix + id;
        var descriptor = new GameInputDeviceDescriptor(
            deviceId,
            productName,
            productName,
            string.Empty,
            controller.HardwareVendorId,
            controller.HardwareProductId,
            0,
            default,
            default,
            id,
            Guid.Empty,
            GameInputDeviceFamily.Hid,
            new GameInputUsage { Page = RawGameControllerConstants.GenericDesktopUsagePage, Id = RawGameControllerConstants.GamepadUsage },
            supported,
            GameInputRumbleMotors.None,
            GameInputSystemButtons.None,
            string.Empty,
            [],
            controls,
            EmptyCapabilities(),
            [],
            [],
            [],
            false,
            string.Empty,
            [])
        {
            Status = GameInputDeviceStatus.Connected
        };
        return new RawGameControllerDevice(controller, descriptor, database);
    }

    private static GameInputStandardCapabilities EmptyCapabilities() => new(GameInputGamepadButtons.None, 0, 0, false, false, false, false, false, false, false, 0, new Dictionary<GameInputKind, IReadOnlyList<byte>>(), new Dictionary<GameInputKind, IReadOnlyList<byte>>());

    private static RawGameControllerState ReadState(
        RawGameControllerDevice device)
    {
        var available = TryRead(
            device,
            out var buttons,
            out var switches,
            out var axes,
            out var timestamp);

        if (!available)
        {
            return new RawGameControllerState(
                device.Descriptor.Id,
                [],
                [],
                [],
                timestamp,
                device.DatabaseEntry,
                false);
        }

        var positions =
            new GameInputSwitchPosition[switches.Length];

        for (var index = 0; index < switches.Length; index++)
        {
            positions[index] = Convert(switches[index]);
        }

        return new RawGameControllerState(
            device.Descriptor.Id,
            buttons,
            positions,
            axes,
            timestamp,
            device.DatabaseEntry,
            true);
    }
    private static GameInputLiveState ReadDetailed(RawGameControllerDevice device)
    {
        if (!TryRead(device, out var buttons, out var switches, out var axes, out var timestamp))
            return GameInputLiveState.Empty(device.Descriptor.Id);
        var controls = new List<GameInputControlValue>();
        controls.AddRange(axes.Select((value, index) => new GameInputControlValue(GameInputControlType.Axis, index, GameInputLabel.None, (float)value)));
        controls.AddRange(buttons.Select((value, index) => new GameInputControlValue(GameInputControlType.Button, index, GameInputLabel.None, value ? 1f : 0f)));
        controls.AddRange(switches.Select((value, index) => new GameInputControlValue(GameInputControlType.Switch, index, GameInputLabel.None, 0f, Convert(value))));
        return new GameInputLiveState(device.Descriptor.Id, timestamp, GameInputKind.Controller, controls, [], GameInputSystemButtons.None, null, null, null, null, true);
    }

    private static bool TryRead(RawGameControllerDevice device, out bool[] buttons, out GameControllerSwitchPosition[] switches, out double[] axes, out ulong timestamp)
    {
        buttons = new bool[device.Controller.ButtonCount];
        switches = new GameControllerSwitchPosition[device.Controller.SwitchCount];
        axes = new double[device.Controller.AxisCount];
        try
        {
            timestamp = device.Controller.GetCurrentReading(buttons, switches, axes);
            return true;
        }
        catch
        {
            timestamp = 0;
            return false;
        }
    }

    private static GameInputSwitchPosition Convert(GameControllerSwitchPosition position) =>
        position switch
        {
            GameControllerSwitchPosition.Up => GameInputSwitchPosition.Up,
            GameControllerSwitchPosition.UpRight => GameInputSwitchPosition.UpRight,
            GameControllerSwitchPosition.Right => GameInputSwitchPosition.Right,
            GameControllerSwitchPosition.DownRight => GameInputSwitchPosition.DownRight,
            GameControllerSwitchPosition.Down => GameInputSwitchPosition.Down,
            GameControllerSwitchPosition.DownLeft => GameInputSwitchPosition.DownLeft,
            GameControllerSwitchPosition.Left => GameInputSwitchPosition.Left,
            GameControllerSwitchPosition.UpLeft => GameInputSwitchPosition.UpLeft,
            _ => GameInputSwitchPosition.Center
        };

}
