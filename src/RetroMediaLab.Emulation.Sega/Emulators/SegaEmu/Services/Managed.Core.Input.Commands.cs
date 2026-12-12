using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private bool _picoPreviousPagePressed, _picoNextPagePressed;

    private bool TryUpdateDeviceCommands(int slot, int player, out ushort buttons)
    {
        buttons = 0;
        if (player >= _polledInput.Controllers.Count) return false;
        var controls = _polledInput.Controllers[player].Controls;
        var device = (SegaInputDeviceType)input_dev[slot];
        if (device == SegaInputDeviceType.Activator)
        {
            for (int zone = 0; zone < ActivatorCommandIds.Zones.Length; zone++)
                if (controls.GetValueOrDefault(ActivatorCommandIds.Zones[zone]) > SegaInputCommandValues.Pressed)
                    buttons |= (ushort)(1 << zone);
            return true;
        }
        string? prefix = device switch
        {
            SegaInputDeviceType.Mouse => SegaInputCommandIds.Mouse,
            SegaInputDeviceType.LightGun => (SegaInputPortType)_system!.Input.PortSystems[slot >> 2] switch
            {
                SegaInputPortType.Menacer => SegaInputCommandIds.Menacer,
                SegaInputPortType.Justifier => SegaInputCommandIds.Justifier,
                _ => SegaInputCommandIds.LightPhaser
            },
            SegaInputDeviceType.Paddle => SegaInputCommandIds.Paddle,
            SegaInputDeviceType.SportsPad => SegaInputCommandIds.SportsPad,
            SegaInputDeviceType.GraphicBoard => SegaInputCommandIds.GraphicBoard,
            SegaInputDeviceType.TerebiOekaki => SegaInputCommandIds.Terebi,
            SegaInputDeviceType.Pico => SegaInputCommandIds.Pico,
            SegaInputDeviceType.Xe1Ap => SegaInputCommandIds.Xe1Ap,
            SegaInputDeviceType.Smash => SegaInputCommandIds.Smash,
            _ => null
        };
        if (prefix is null || !controls.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal))) return false;

        bool Press(string command) => controls.GetValueOrDefault(prefix + command) > SegaInputCommandValues.Pressed;
        short Axis(string command, int axis, bool relative = false)
        {
            if (command != SegaInputCommandIds.AxisZ && _polledInput.Controllers[player].Pointer is { } pointer)
                return relative ? (short)(axis == 0 ? pointer.DeltaX : pointer.DeltaY) : ReadPointingAxis(player, (uint)axis);
            int maximum = relative ? SegaInputCommandValues.ByteMaximum : short.MaxValue;
            return controls.TryGetValue(prefix + command, out float value)
                ? (short)Math.Round(Math.Clamp(value, -1f, 1f) * maximum) : relative ? (short)0 : ReadPointingAxis(player, (uint)axis);
        }
        ushort pressed = 0;
        void Button(string command, SegaInputButtons bit) { if (Press(command)) pressed |= (ushort)bit; }
        short x = 0, y = 0;
        if (device != SegaInputDeviceType.SportsPad)
        {
            x = Axis(SegaInputCommandIds.AxisX, 0);
            y = Axis(SegaInputCommandIds.AxisY, 1);
        }
        int analog = slot * 2;
        switch (device)
        {
            case SegaInputDeviceType.Mouse:
                input_analog[analog] = (short)Math.Clamp((int)Axis(SegaInputCommandIds.AxisX, 0, true),
                    -SegaInputCommandValues.ByteMaximum, SegaInputCommandValues.ByteMaximum);
                int mouseY = Axis(SegaInputCommandIds.AxisY, 1, true);
                input_analog[analog + 1] = (short)Math.Clamp(invert_mouse != 0 ? mouseY : -mouseY,
                    -SegaInputCommandValues.ByteMaximum, SegaInputCommandValues.ByteMaximum);
                Button(SegaInputCommandIds.Left, SegaInputButtons.MOUSE_LEFT);
                Button(SegaInputCommandIds.Right, SegaInputButtons.MOUSE_RIGHT);
                Button(SegaInputCommandIds.Middle, SegaInputButtons.MOUSE_CENTER);
                Button(SegaInputCommandIds.Start, SegaInputButtons.START);
                break;
            case SegaInputDeviceType.LightGun:
                input_analog[analog] = (short)((x + SegaInputCommandValues.AnalogCenter) * viewport_w / SegaInputCommandValues.AnalogRange);
                input_analog[analog + 1] = (short)((y + SegaInputCommandValues.AnalogCenter) * viewport_h / SegaInputCommandValues.AnalogRange);
                Button(SegaInputCommandIds.Trigger, SegaInputButtons.A);
                Button(SegaInputCommandIds.Start, SegaInputButtons.START);
                Button(SegaInputCommandIds.Button1, SegaInputButtons.B);
                Button(SegaInputCommandIds.Button2, SegaInputButtons.C);
                Button(SegaInputCommandIds.Auxiliary, SegaInputButtons.START);
                break;
            case SegaInputDeviceType.Paddle:
                input_analog[analog] = (short)((x + SegaInputCommandValues.ByteCenter) >> SegaInputCommandValues.ByteShift);
                Button(SegaInputCommandIds.Button1, SegaInputButtons.BUTTON1);
                Button(SegaInputCommandIds.Button2, SegaInputButtons.BUTTON2);
                break;
            case SegaInputDeviceType.SportsPad:
                int TrackballAxis(string axis, int index) => _polledInput.Controllers[player].Pointer is not null ? ReadTrackballDelta(player, index)
                    : controls.TryGetValue(prefix + axis, out float value)
                    ? (int)Math.Round(value * SegaInputCommandValues.TrackballMaximumStep) : ReadTrackballDelta(player, index);
                UpdateSportsPad(slot, TrackballAxis(SegaInputCommandIds.AxisX, 0), TrackballAxis(SegaInputCommandIds.AxisY, 1));
                Button(SegaInputCommandIds.Button1, SegaInputButtons.BUTTON1);
                Button(SegaInputCommandIds.Button2, SegaInputButtons.BUTTON2);
                break;
            case SegaInputDeviceType.GraphicBoard:
            case SegaInputDeviceType.TerebiOekaki:
                int maximum = device == SegaInputDeviceType.GraphicBoard ? SegaInputCommandValues.ByteMaximum : SegaInputCommandValues.TerebiMaximum;
                input_analog[analog] = (short)((x + SegaInputCommandValues.AnalogCenter) * maximum / SegaInputCommandValues.AnalogRange);
                input_analog[analog + 1] = (short)((y + SegaInputCommandValues.AnalogCenter) * maximum / SegaInputCommandValues.AnalogRange);
                Button(SegaInputCommandIds.Pen, device == SegaInputDeviceType.GraphicBoard ? SegaInputButtons.GRAPHIC_PEN : SegaInputButtons.BUTTON1);
                Button(SegaInputCommandIds.Do, SegaInputButtons.GRAPHIC_DO);
                Button(SegaInputCommandIds.Menu, SegaInputButtons.GRAPHIC_MENU);
                break;
            case SegaInputDeviceType.Pico:
                input_analog[analog] = (short)(SegaInputCommandValues.PicoLeft +
                    (x + SegaInputCommandValues.AnalogCenter) * (SegaInputCommandValues.PicoRight - SegaInputCommandValues.PicoLeft) / SegaInputCommandValues.AnalogRange);
                input_analog[analog + 1] = (short)(SegaInputCommandValues.PicoTop +
                    (y + SegaInputCommandValues.AnalogCenter) * (SegaInputCommandValues.PicoBottom - SegaInputCommandValues.PicoTop) / SegaInputCommandValues.AnalogRange
                    + (Press(SegaInputCommandIds.Storyware) ? SegaInputCommandValues.PicoStorywareOffset : 0));
                Button(SegaInputCommandIds.Pen, SegaInputButtons.PICO_PEN);
                Button(SegaInputCommandIds.Red, SegaInputButtons.PICO_RED);
                Button(SegaInputCommandIds.Up, SegaInputButtons.UP); Button(SegaInputCommandIds.Down, SegaInputButtons.DOWN);
                Button(SegaInputCommandIds.DirectionLeft, SegaInputButtons.LEFT); Button(SegaInputCommandIds.DirectionRight, SegaInputButtons.RIGHT);
                bool previous = Press(SegaInputCommandIds.PreviousPage), next = Press(SegaInputCommandIds.NextPage);
                if (previous && !_picoPreviousPagePressed) pico_current = (byte)((pico_current - 1) & SegaInputCommandValues.PicoPageMask);
                if (next && !_picoNextPagePressed) pico_current = (byte)((pico_current + 1) & SegaInputCommandValues.PicoPageMask);
                _picoPreviousPagePressed = previous; _picoNextPagePressed = next;
                break;
            case SegaInputDeviceType.Xe1Ap:
                input_analog[analog] = (short)((x + SegaInputCommandValues.ByteCenter) >> SegaInputCommandValues.ByteShift);
                input_analog[analog + 1] = (short)((y + SegaInputCommandValues.ByteCenter) >> SegaInputCommandValues.ByteShift);
                input_analog[(slot + 1) * 2] = controls.ContainsKey(prefix + SegaInputCommandIds.AxisZ)
                    ? (short)((Axis(SegaInputCommandIds.AxisZ, 0) + SegaInputCommandValues.ByteCenter) >> SegaInputCommandValues.ByteShift)
                    : ReadXe1ApThrottle(player);
                Button(SegaInputCommandIds.ButtonA, SegaInputButtons.XE_A); Button(SegaInputCommandIds.ButtonB, SegaInputButtons.XE_B);
                Button(SegaInputCommandIds.ButtonC, SegaInputButtons.XE_C); Button(SegaInputCommandIds.ButtonD, SegaInputButtons.XE_D);
                Button(SegaInputCommandIds.ButtonE1, SegaInputButtons.XE_E1); Button(SegaInputCommandIds.ButtonE2, SegaInputButtons.XE_E2);
                Button(SegaInputCommandIds.Select, SegaInputButtons.XE_SELECT); Button(SegaInputCommandIds.Start, SegaInputButtons.XE_START);
                break;
            case SegaInputDeviceType.Smash:
                for (int zone = 0; zone < SegaInputCommandValues.SmashZones.Length; zone++)
                    if (Press(SegaInputCommandIds.Zone + (zone + 1))) pressed |= SegaInputCommandValues.SmashZones[zone];
                break;
            default: return false;
        }
        buttons = pressed;
        return true;
    }

    private short ReadXe1ApThrottle(int player)
    {
        int x = ReadEmulatedInput((uint)player, SegaInputCommandValues.AnalogHostDevice,
            SegaInputCommandValues.SecondaryStick, SegaInputCommandValues.HorizontalAxis);
        int y = ReadEmulatedInput((uint)player, SegaInputCommandValues.AnalogHostDevice,
            SegaInputCommandValues.SecondaryStick, SegaInputCommandValues.VerticalAxis);
        return (short)(abs(x) > abs(y)
            ? (x + SegaInputCommandValues.ByteCenter) >> SegaInputCommandValues.ByteShift
            : (SegaInputCommandValues.AnalogCenter - y) >> SegaInputCommandValues.ByteShift);
    }

    private int ReadTrackballDelta(int player, int axis) => axis == 0 ? Pointing((uint)player).DeltaX : Pointing((uint)player).DeltaY;

    private void UpdateSportsPad(int slot, int deltaX, int deltaY)
    {
        int index = slot * 2;
        input_analog[index] = (short)((input_analog[index] + deltaX) & SegaInputCommandValues.ByteMaximum);
        input_analog[index + 1] = (short)((input_analog[index + 1] - deltaY) & SegaInputCommandValues.ByteMaximum);
    }
}
