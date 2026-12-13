using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Constants.Input.Emulation.Windows;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Services.Input.Emulation.Windows;

internal static class GameInputEmulationStateMapper
{
    internal static EmulationControllerState MapGamepad(string deviceId, GameInputGamepadState gamepad, GameInputSystemButtons system)
    {
        uint buttons = 0;
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.B, EmulationControllerButtonBit.B);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.Y, EmulationControllerButtonBit.Y);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.View, EmulationControllerButtonBit.View);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.Menu, EmulationControllerButtonBit.Menu);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.DPadUp, EmulationControllerButtonBit.DPadUp);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.DPadDown, EmulationControllerButtonBit.DPadDown);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.DPadLeft, EmulationControllerButtonBit.DPadLeft);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.DPadRight, EmulationControllerButtonBit.DPadRight);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.A, EmulationControllerButtonBit.A);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.X, EmulationControllerButtonBit.X);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.LeftShoulder, EmulationControllerButtonBit.LeftShoulder);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.RightShoulder, EmulationControllerButtonBit.RightShoulder);
        if (gamepad.LeftTrigger > GameInputEmulationMappingConstants.TriggerPressedThreshold ||
            gamepad.Buttons.HasFlag(GameInputGamepadButtons.LeftTriggerButton))
            buttons |= Bit(EmulationControllerButtonBit.LeftTrigger);
        if (gamepad.RightTrigger > GameInputEmulationMappingConstants.TriggerPressedThreshold ||
            gamepad.Buttons.HasFlag(GameInputGamepadButtons.RightTriggerButton))
            buttons |= Bit(EmulationControllerButtonBit.RightTrigger);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.LeftThumbstick, EmulationControllerButtonBit.LeftThumbstick);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.RightThumbstick, EmulationControllerButtonBit.RightThumbstick);
        if (system.HasFlag(GameInputSystemButtons.Guide)) buttons |= Bit(EmulationControllerButtonBit.Guide);
        if (system.HasFlag(GameInputSystemButtons.Share)) buttons |= Bit(EmulationControllerButtonBit.Share);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.PaddleLeft1, EmulationControllerButtonBit.PaddleLeft1);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.PaddleLeft2, EmulationControllerButtonBit.PaddleLeft2);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.PaddleRight1, EmulationControllerButtonBit.PaddleRight1);
        buttons = Set(buttons, gamepad.Buttons, GameInputGamepadButtons.PaddleRight2, EmulationControllerButtonBit.PaddleRight2);
        return new EmulationControllerState(buttons,
            Axis(gamepad.LeftThumbstickX), Axis(-gamepad.LeftThumbstickY),
            Axis(gamepad.RightThumbstickX), Axis(-gamepad.RightThumbstickY),
            Trigger(gamepad.LeftTrigger), Trigger(gamepad.RightTrigger)) { DeviceId = deviceId };
    }

    internal static EmulationControllerState Map(
        GameInputControllerState state)
    {
        var controls = new Dictionary<string, float>(
            StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < state.Buttons.Length; index++)
        {
            controls[
                $"{GameInputEmulationMappingConstants.ButtonControlPrefix}{index}"]
                = state.Buttons[index] != 0 ? 1f : 0f;
        }

        for (var index = 0; index < state.Axes.Length; index++)
        {
            controls[
                $"{GameInputEmulationMappingConstants.AxisControlPrefix}{index}"]
                = state.Axes[index];
        }

        for (var index = 0; index < state.Switches.Length; index++)
        {
            controls[
                $"{GameInputEmulationMappingConstants.SwitchControlPrefix}{index}"]
                = state.Switches[index];
        }

        var result = state.Gamepad is { } gamepad
            ? MapGamepad(
                state.DeviceId,
                gamepad,
                state.SystemButtons)
            : EmulationControllerState.Empty with
            {
                DeviceId = state.DeviceId
            };

        if (controls.Count == 0)
            return result;

        return result with
        {
            Controls = new EmulationControllerControls(controls)
        };
    }

    private static uint Set(uint result, GameInputGamepadButtons buttons, GameInputGamepadButtons source, EmulationControllerButtonBit target) => (buttons & source) == 0 ? result : result | Bit(target);

    private static uint Bit(EmulationControllerButtonBit target) => 1u << (int)target;
    private static short Trigger(float value) => Axis(Math.Clamp(value, 0f, 1f));
    private static short Axis(float value) => (short)Math.Round(Math.Clamp(value, -1f, 1f) * short.MaxValue);
}
