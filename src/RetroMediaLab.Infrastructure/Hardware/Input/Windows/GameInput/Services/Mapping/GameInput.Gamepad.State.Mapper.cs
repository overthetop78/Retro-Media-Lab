namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal static class GameInputGamepadStateMapper
{
    internal static GameInputGamepadState Map(IGameInputMapper mapper, float[] axisStates, byte[] buttonStates, int[] switchStates)
    {
        var mapped = new GameInputGamepadState
        {
            LeftTrigger = ReadMappedAxis(mapper, GameInputGamepadAxes.LeftTrigger, axisStates, buttonStates, switchStates, 0f),
            RightTrigger = ReadMappedAxis(mapper, GameInputGamepadAxes.RightTrigger, axisStates, buttonStates, switchStates, 0f),
            LeftThumbstickX = ToThumbAxis(ReadMappedAxis(mapper, GameInputGamepadAxes.LeftThumbstickX, axisStates, buttonStates, switchStates, .5f)),
            LeftThumbstickY = ToThumbAxis(ReadMappedAxis(mapper, GameInputGamepadAxes.LeftThumbstickY, axisStates, buttonStates, switchStates, .5f)),
            RightThumbstickX = ToThumbAxis(ReadMappedAxis(mapper, GameInputGamepadAxes.RightThumbstickX, axisStates, buttonStates, switchStates, .5f)),
            RightThumbstickY = ToThumbAxis(ReadMappedAxis(mapper, GameInputGamepadAxes.RightThumbstickY, axisStates, buttonStates, switchStates, .5f))
        };
        foreach (var button in Enum.GetValues<GameInputGamepadButtons>())
            if (button != 0 && ReadMappedButton(mapper, button, axisStates, buttonStates, switchStates))
                mapped.Buttons |= button;
        return mapped;
    }

    private static float ReadMappedAxis(IGameInputMapper mapper, GameInputGamepadAxes axis, float[] axes, byte[] buttons, int[] switches, float unmappedValue)
    {
        if (!mapper.GetGamepadAxisMappingInfo(axis, out var mapping)) return unmappedValue;
        var value = mapping.ControllerElementKind switch
        {
            GameInputElementKind.Axis when mapping.ControllerIndex < axes.Length => axes[mapping.ControllerIndex],
            GameInputElementKind.Button when mapping.ControllerIndex < buttons.Length => ReadButtonAxis(mapping, buttons),
            GameInputElementKind.Switch when mapping.ControllerIndex < switches.Length =>
                ReadSwitchAxis(switches[mapping.ControllerIndex], (int)mapping.ReferenceDirection),
            _ => 0f
        };
        return mapping.IsInverted ? 1f - value : value;
    }

    private static float ReadButtonAxis(GameInputAxisMapping mapping, byte[] buttons)
    {
        var maximum = buttons[mapping.ControllerIndex] != 0;
        if (!mapping.FromTwoButtons || mapping.ButtonMinIndexValue >= buttons.Length)
            return maximum ? 1f : 0f;
        var minimum = buttons[mapping.ButtonMinIndexValue] != 0;
        return maximum == minimum ? .5f : maximum ? 1f : 0f;
    }

    private static float ReadSwitchAxis(int position, int referenceDirection)
    {
        if (position == 0) return .5f;
        if (position == referenceDirection) return 1f;
        var opposite = ((referenceDirection - GameInputControllerMappingConstants.FirstSwitchDirection +
                         GameInputControllerMappingConstants.CardinalDirectionCount) %
                        GameInputControllerMappingConstants.SwitchDirectionCount) +
                       GameInputControllerMappingConstants.FirstSwitchDirection;
        return position == opposite ? 0f : .5f;
    }

    private static bool ReadMappedButton(IGameInputMapper mapper, GameInputGamepadButtons button, float[] axes, byte[] buttons, int[] switches)
    {
        if (!mapper.GetGamepadButtonMappingInfo(button, out var mapping)) return false;
        return mapping.ControllerElementKind switch
        {
            GameInputElementKind.Button when mapping.ControllerIndex < buttons.Length => buttons[mapping.ControllerIndex] != 0,
            GameInputElementKind.Axis when mapping.ControllerIndex < axes.Length =>
                mapping.IsInverted ? axes[mapping.ControllerIndex] < .5f : axes[mapping.ControllerIndex] > .5f,
            GameInputElementKind.Switch when mapping.ControllerIndex < switches.Length =>
                switches[mapping.ControllerIndex] == (int)mapping.SwitchPosition,
            _ => false
        };
    }

    private static float ToThumbAxis(float value) => Math.Clamp(value * 2f - 1f, -1f, 1f);

}
