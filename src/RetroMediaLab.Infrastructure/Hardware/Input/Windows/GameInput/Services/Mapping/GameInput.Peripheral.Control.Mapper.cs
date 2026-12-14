using System.Globalization;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal static class GameInputPeripheralControlMapper
{
    internal static void Map(
        GameInputLiveState state,
        Dictionary<string, float> destination)
    {
        destination.Clear();

        foreach (var control in state.Controls)
        {
            string index = control.Index.ToString(
                CultureInfo.InvariantCulture);

            switch (control.Type)
            {
                case GameInputControlType.Button:

                    destination[
                        PeripheralPhysicalSourceIds.ButtonPrefix
                        + index] =
                            control.IsPressed ? 1f : 0f;

                    break;

                case GameInputControlType.Axis:

                    destination[
                        PeripheralPhysicalSourceIds.AxisPrefix
                        + index] =
                            control.Value;

                    break;

                case GameInputControlType.Switch:

                    MapSwitch(
                        index,
                        control.SwitchPosition,
                        destination);

                    break;
            }
        }

        if (state.Gamepad is { } gamepad)
        {
            MapGamepad(
                gamepad,
                destination);
        }

        MapSystemButtons(state.SystemButtons, destination);
    }

    private static void MapSystemButtons(
        GameInputSystemButtons buttons,
        Dictionary<string, float> destination)
    {
        destination[
            PeripheralPhysicalSourceIds.GamepadGuide] =

            (buttons & GameInputSystemButtons.Guide) != 0

                ? 1f
                : 0f;

        destination[
            PeripheralPhysicalSourceIds.GamepadShare] =

            (buttons & GameInputSystemButtons.Share) != 0

                ? 1f
                : 0f;
    }

    private static void MapGamepad(
        GameInputGamepadState gamepad,
        Dictionary<string, float> destination)
    {
        destination[
            PeripheralPhysicalSourceIds.GamepadLeftX] =
                gamepad.LeftThumbstickX;

        destination[
            PeripheralPhysicalSourceIds.GamepadLeftY] =
                gamepad.LeftThumbstickY;

        destination[
            PeripheralPhysicalSourceIds.GamepadRightX] =
                gamepad.RightThumbstickX;

        destination[
            PeripheralPhysicalSourceIds.GamepadRightY] =
                gamepad.RightThumbstickY;

        destination[
            PeripheralPhysicalSourceIds.GamepadLeftTrigger] =
                gamepad.LeftTrigger;

        destination[
            PeripheralPhysicalSourceIds.GamepadRightTrigger] =
                gamepad.RightTrigger;

        var buttons = Convert.ToUInt64(
            gamepad.Buttons);

        while (buttons != 0)
        {
            int bit =
                System.Numerics.BitOperations
                    .TrailingZeroCount(buttons);

            ulong mask = 1UL << bit;

            destination[
                PeripheralPhysicalSourceIds
                    .GamepadButtonPrefix
                + bit.ToString(
                    CultureInfo.InvariantCulture)] = 1f;

            buttons &= ~mask;
        }
    }

    private static void MapSwitch(
        string index,
        GameInputSwitchPosition position,
        Dictionary<string, float> destination)
    {
        var prefix =
            PeripheralPhysicalSourceIds.SwitchPrefix
            + index
            + PeripheralPhysicalSourceIds.Separator;

        destination[prefix + PeripheralPhysicalSourceIds.Up] =
            position is
                GameInputSwitchPosition.Up
                or GameInputSwitchPosition.UpLeft
                or GameInputSwitchPosition.UpRight
                    ? 1f : 0f;

        destination[prefix + PeripheralPhysicalSourceIds.Down] =
            position is
                GameInputSwitchPosition.Down
                or GameInputSwitchPosition.DownLeft
                or GameInputSwitchPosition.DownRight
                    ? 1f : 0f;

        destination[prefix + PeripheralPhysicalSourceIds.Left] =
            position is
                GameInputSwitchPosition.Left
                or GameInputSwitchPosition.UpLeft
                or GameInputSwitchPosition.DownLeft
                    ? 1f : 0f;

        destination[prefix + PeripheralPhysicalSourceIds.Right] =
            position is
                GameInputSwitchPosition.Right
                or GameInputSwitchPosition.UpRight
                or GameInputSwitchPosition.DownRight
                    ? 1f : 0f;
    }
}
