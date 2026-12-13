using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.Tests.Infrastructure.Hardware.Input;

public sealed class GameInputPeripheralControlMapperTests
{
    [Fact]
    public void RawControlsKeepIndexesAndDiagonalPositionsAndClearPreviousValues()
    {
        var state = GameInputLiveState.Empty("device") with
        {
            Controls =
            [
                new(GameInputControlType.Button, 3, GameInputLabel.None, 1f),
                new(GameInputControlType.Axis, 5, GameInputLabel.None, -0.4f),
                new(GameInputControlType.Switch, 1, GameInputLabel.None, 0f, GameInputSwitchPosition.UpRight)
            ]
        };
        var values = new Dictionary<string, float>(StringComparer.Ordinal) { ["stale"] = 1f };
        GameInputPeripheralControlMapper.Map(state, values);
        Assert.DoesNotContain("stale", values.Keys);
        Assert.Equal(1f, values["button:3"]);
        Assert.Equal(-0.4f, values["axis:5"]);
        Assert.Equal(1f, values["switch:1:up"]);
        Assert.Equal(1f, values["switch:1:right"]);
        Assert.Equal(0f, values["switch:1:down"]);
        Assert.Equal(0f, values["switch:1:left"]);
        GameInputPeripheralControlMapper.Map(GameInputLiveState.Empty("device"), values);
        Assert.Empty(values);
    }

    [Fact]
    public void StandardGamepadValuesPreserveAxesAndIndividualButtonBits()
    {
        var state = GameInputLiveState.Empty("device") with
        {
            Gamepad = new GameInputGamepadState
            {
                Buttons = GameInputGamepadButtons.A | GameInputGamepadButtons.B,
                LeftThumbstickX = -0.25f,
                RightThumbstickY = 0.75f,
                LeftTrigger = 0.5f
            }
        };
        var values = new Dictionary<string, float>(StringComparer.Ordinal);
        GameInputPeripheralControlMapper.Map(state, values);
        Assert.Equal(-0.25f, values[PeripheralPhysicalSourceIds.GamepadLeftX]);
        Assert.Equal(0.75f, values[PeripheralPhysicalSourceIds.GamepadRightY]);
        Assert.Equal(0.5f, values[PeripheralPhysicalSourceIds.GamepadLeftTrigger]);
        Assert.Equal(1f, values["gamepad:button:2"]);
        Assert.Equal(1f, values["gamepad:button:3"]);
        Assert.DoesNotContain("gamepad:button:0", values.Keys);
    }
}
