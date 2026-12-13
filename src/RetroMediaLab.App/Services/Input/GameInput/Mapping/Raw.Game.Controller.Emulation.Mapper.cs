using C = RetroMediaLab.App.Constants.Input.GameInput.RawGameControllerMappingConstants;
using RetroMediaLab.Emulation;
using RetroMediaLab.Infrastructure.Hardware.Input.SDL;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;
using Windows.Gaming.Input;

namespace RetroMediaLab.App.Services.Input.GameInput;

internal static class RawGameControllerEmulationMapper
{
    internal static EmulationControllerState Map(RawGameControllerState state)
    {
        if (!state.IsAvailable)
            return EmulationControllerState.Empty with { DeviceId = state.DeviceId };
        var buttons = state.Buttons;
        var switches = state.Switches;
        var axes = state.Axes;
        var values = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        AddMappedControls(values, state.DatabaseEntry, buttons, switches, axes);
        for (var index = 0; index < buttons.Length; index++)
            values.TryAdd($"{C.ButtonControlPrefix}{index + C.ControlNumberOffset}", buttons[index] ? 1f : 0f);
        for (var index = 0; index < axes.Length; index++)
            values.TryAdd($"{C.AxisControlPrefix}{index}", (float)axes[index]);
        AddSwitches(values, switches);
        return new EmulationControllerState(
            0,
            MappedAxis(state.DatabaseEntry, axes, C.SdlLeftX),
            MappedAxis(state.DatabaseEntry, axes, C.SdlLeftY),
            MappedAxis(state.DatabaseEntry, axes, C.SdlRightX),
            MappedAxis(state.DatabaseEntry, axes, C.SdlRightY),
            MappedTrigger(state.DatabaseEntry, axes, buttons, C.SdlLeftTrigger),
            MappedTrigger(state.DatabaseEntry, axes, buttons, C.SdlRightTrigger))
        {
            DeviceId = state.DeviceId,
            Controls = new EmulationControllerControls(values)
        };
    }

    private static void AddMappedControls(IDictionary<string, float> values, SdlControllerDatabaseEntry? entry, IReadOnlyList<bool> buttons, IReadOnlyList<GameControllerSwitchPosition> switches, IReadOnlyList<double> axes)
    {
        if (entry is null) return;
        foreach (var mapping in entry.Mappings)
        {
            var name = LogicalControlName(mapping.Key);
            if (name is null) continue;
            values[name] = ReadMappedValue(mapping.Value, buttons, switches, axes);
        }
    }

    private static string? LogicalControlName(string name) => name.ToLowerInvariant() switch
    {
        C.SdlA => C.ButtonA, C.SdlB => C.ButtonB, C.SdlX => C.ButtonX, C.SdlY => C.ButtonY,
        C.SdlBack => C.View, C.SdlStart => C.Menu, C.SdlGuide => C.Guide,
        C.SdlLeftShoulder => C.LeftShoulder, C.SdlRightShoulder => C.RightShoulder,
        C.SdlLeftTrigger => C.LeftTrigger, C.SdlRightTrigger => C.RightTrigger,
        C.SdlLeftStick => C.LeftStickClick, C.SdlRightStick => C.RightStickClick,
        C.SdlDpadUp => C.DpadUp, C.SdlDpadDown => C.DpadDown,
        C.SdlDpadLeft => C.DpadLeft, C.SdlDpadRight => C.DpadRight,
        _ => null
    };

    private static float ReadMappedValue(string source, IReadOnlyList<bool> buttons, IReadOnlyList<GameControllerSwitchPosition> switches, IReadOnlyList<double> axes)
    {
        var value = source.Trim();
        if (value.Length > 1 && value[0] == 'b' &&
            int.TryParse(value.AsSpan(1), out var button) && button < buttons.Count)
            return buttons[button] ? 1f : 0f;
        var sign = value.Length > 0 && (value[0] == '+' || value[0] == '-') ? value[0] : '\0';
        var axisText = sign == '\0' ? value : value[1..];
        if (axisText.Length > 1 && axisText[0] == 'a' &&
            int.TryParse(axisText.AsSpan(1), out var axis) && axis < axes.Count)
            return sign == '-' ? (axes[axis] < C.NegativeAxisThreshold ? 1f : 0f) : sign == '+' ? (axes[axis] > C.PositiveAxisThreshold ? 1f : 0f) : (float)axes[axis];
        if (value.Length > 3 && value[0] == 'h')
        {
            var parts = value[1..].Split('.');
            if (parts.Length == 2 && int.TryParse(parts[0], out var hat) && hat < switches.Count &&
                int.TryParse(parts[1], out var mask))
                return HatMatches(switches[hat], mask) ? 1f : 0f;
        }
        return 0f;
    }

    private static bool HatMatches(GameControllerSwitchPosition position, int mask) => (mask & C.UpHatMask) != 0 && HasDirection(position, C.Up) || (mask & C.RightHatMask) != 0 && HasDirection(position, C.Right) || (mask & C.DownHatMask) != 0 && HasDirection(position, C.Down) || (mask & C.LeftHatMask) != 0 && HasDirection(position, C.Left);

    private static short MappedAxis(SdlControllerDatabaseEntry? entry, IReadOnlyList<double> axes, string name)
    {
        if (entry is null || !entry.Mappings.TryGetValue(name, out var source) ||
            source.Length < 2 || source[0] != 'a' ||
            !int.TryParse(source.AsSpan(1), out var index))
            return 0;
        return Axis(axes, index);
    }

    private static byte MappedTrigger(SdlControllerDatabaseEntry? entry, IReadOnlyList<double> axes, IReadOnlyList<bool> buttons, string name)
    {
        if (entry is null || !entry.Mappings.TryGetValue(name, out var source)) return 0;
        return (byte)Math.Clamp(Math.Round(ReadMappedValue(source, buttons, [], axes) * byte.MaxValue), byte.MinValue, byte.MaxValue);
    }

    private static short Axis(IReadOnlyList<double> axes, int index)
    {
        if (index >= axes.Count) return 0;
        return (short)Math.Clamp(Math.Round((axes[index] * 2d - 1d) * short.MaxValue), short.MinValue, short.MaxValue);
    }

    private static void AddSwitches(IDictionary<string, float> values, IReadOnlyList<GameControllerSwitchPosition> switches)
    {
        for (var index = 0; index < switches.Count; index++)
        {
            var position = switches[index];
            foreach (var direction in new[] { C.Up, C.Down, C.Left, C.Right })
                values[$"{C.SwitchControlPrefix}{index + C.ControlNumberOffset}{direction}"] = HasDirection(position, direction) ? 1f : 0f;
            if (index != 0) continue;
            values[C.DpadUp] = HasDirection(position, C.Up) ? 1f : 0f;
            values[C.DpadDown] = HasDirection(position, C.Down) ? 1f : 0f;
            values[C.DpadLeft] = HasDirection(position, C.Left) ? 1f : 0f;
            values[C.DpadRight] = HasDirection(position, C.Right) ? 1f : 0f;
        }
    }

    private static bool HasDirection(GameControllerSwitchPosition position, string direction) =>
        direction switch
        {
            C.Up => position is GameControllerSwitchPosition.Up or
                GameControllerSwitchPosition.UpLeft or GameControllerSwitchPosition.UpRight,
            C.Down => position is GameControllerSwitchPosition.Down or
                GameControllerSwitchPosition.DownLeft or GameControllerSwitchPosition.DownRight,
            C.Left => position is GameControllerSwitchPosition.Left or
                GameControllerSwitchPosition.UpLeft or GameControllerSwitchPosition.DownLeft,
            C.Right => position is GameControllerSwitchPosition.Right or
                GameControllerSwitchPosition.UpRight or GameControllerSwitchPosition.DownRight,
            _ => false
        };

}
