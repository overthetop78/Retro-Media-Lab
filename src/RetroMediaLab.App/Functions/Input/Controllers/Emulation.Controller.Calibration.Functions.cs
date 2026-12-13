using RetroMediaLab.Infrastructure.Hardware.Input.Calibration;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Services.Input.GameInput;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Functions.Input.Controllers;

internal static class EmulationControllerCalibrationFunctions
{
    internal static EmulationControllerState ApplyConfigured(EmulationControllerState state) => Apply(state, ControllerAnalogDeadZoneProfileStore.Get(state.DeviceId));

    internal static GameInputLiveState ApplyConfigured(GameInputLiveState state) => Apply(state, ControllerAnalogDeadZoneProfileStore.Get(state.DeviceId));

    internal static EmulationControllerState Apply(EmulationControllerState state, ControllerAnalogDeadZoneProfile profile)
    {
        profile = profile.Normalize();
        var left = ControllerAnalogDeadZoneFunctions.ApplyStick(state.LeftX / (float)short.MaxValue, state.LeftY / (float)short.MaxValue, profile);
        var right = ControllerAnalogDeadZoneFunctions.ApplyStick(state.RightX / (float)short.MaxValue, state.RightY / (float)short.MaxValue, profile);
        var leftTrigger = ControllerAnalogDeadZoneFunctions.ApplyTrigger(state.LeftTrigger / (float)short.MaxValue, profile.TriggerPercent);
        var rightTrigger = ControllerAnalogDeadZoneFunctions.ApplyTrigger(state.RightTrigger / (float)short.MaxValue, profile.TriggerPercent);
        var buttons = ApplyTriggerButtons(state.Buttons, leftTrigger, rightTrigger, profile.TriggerPercent);
        return state with
        {
            Buttons = buttons,
            LeftX = ToShort(left.X),
            LeftY = ToShort(left.Y),
            RightX = ToShort(right.X),
            RightY = ToShort(right.Y),
            LeftTrigger = ToShort(leftTrigger),
            RightTrigger = ToShort(rightTrigger)
        };
    }

    internal static GameInputLiveState Apply(GameInputLiveState state, ControllerAnalogDeadZoneProfile profile)
    {
        if (state.Gamepad is not { } gamepad) return state;
        profile = profile.Normalize();
        var left = ControllerAnalogDeadZoneFunctions.ApplyStick(gamepad.LeftThumbstickX, gamepad.LeftThumbstickY, profile);
        var right = ControllerAnalogDeadZoneFunctions.ApplyStick(gamepad.RightThumbstickX, gamepad.RightThumbstickY, profile);
        var leftTrigger = ControllerAnalogDeadZoneFunctions.ApplyTrigger(gamepad.LeftTrigger, profile.TriggerPercent);
        var rightTrigger = ControllerAnalogDeadZoneFunctions.ApplyTrigger(gamepad.RightTrigger, profile.TriggerPercent);
        if (profile.TriggerPercent > 0)
        {
            gamepad.Buttons &= ~(GameInputGamepadButtons.LeftTriggerButton | GameInputGamepadButtons.RightTriggerButton);
            if (leftTrigger > 0f) gamepad.Buttons |= GameInputGamepadButtons.LeftTriggerButton;
            if (rightTrigger > 0f) gamepad.Buttons |= GameInputGamepadButtons.RightTriggerButton;
        }
        gamepad.LeftThumbstickX = left.X;
        gamepad.LeftThumbstickY = left.Y;
        gamepad.RightThumbstickX = right.X;
        gamepad.RightThumbstickY = right.Y;
        gamepad.LeftTrigger = leftTrigger;
        gamepad.RightTrigger = rightTrigger;
        return state with { Gamepad = gamepad };
    }

    private static uint ApplyTriggerButtons(uint buttons, float left, float right, int deadZonePercent)
    {
        if (deadZonePercent <= 0) return buttons;
        const uint triggerMask = (1u << 12) | (1u << 13);
        buttons &= ~triggerMask;
        if (left > 0f) buttons |= 1u << 12;
        if (right > 0f) buttons |= 1u << 13;
        return buttons;
    }

    private static short ToShort(float value) => (short)Math.Round(Math.Clamp(value, -1f, 1f) * short.MaxValue);
}
