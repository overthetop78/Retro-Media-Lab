using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

namespace RetroMediaLab.Tests.Infrastructure.Hardware.Input;

public sealed class GameInputPeripheralControlMapperTests
{
    [Theory]
    [InlineData(-0.75f, 0.6f)]
    [InlineData(0.75f, -0.6f)]
    public void SignedAxesAndSystemButtonsReachIndependentPhysicalPositions(float x, float y)
    {
        var state = GameInputLiveState.Empty("device") with
        {
            SystemButtons = GameInputSystemButtons.Guide | GameInputSystemButtons.Share,
            Gamepad = new GameInputGamepadState { LeftThumbstickX = x, LeftThumbstickY = y, RightThumbstickX = -x, RightThumbstickY = -y }
        };
        var sources = new Dictionary<string, float>();
        GameInputPeripheralControlMapper.Map(state, sources);
        Assert.True(RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals.PeripheralHardwareCatalog.TryGetPhysicalMapping(
            RetroMediaLab.Emulation.Constants.PeripheralHardwareIds.XboxSeries, PeripheralPhysicalBackendIds.GameInput, null, out var mapping));
        var values = new RetroMediaLab.Infrastructure.Hardware.Input.Contracts.PeripheralControlValue[mapping!.Controls.Count];
        RetroMediaLab.Infrastructure.Hardware.Input.Services.PeripheralPhysicalControlProjection.Project(mapping.Controls, sources, values);
        float Value(string id, string? position = null) => Assert.Single(values, value => value.ControlId == id && value.PositionId == position).Value;
        Assert.Equal(x, Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.LeftStickX));
        Assert.Equal(y, Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.LeftStickY));
        Assert.Equal(Math.Max(0, -x), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.LeftStickX, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Left));
        Assert.Equal(Math.Max(0, x), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.LeftStickX, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Right));
        Assert.Equal(Math.Max(0, y), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.LeftStickY, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Up));
        Assert.Equal(Math.Max(0, -y), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.LeftStickY, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Down));
        Assert.Equal(Math.Max(0, x), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.RightStickX, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Left));
        Assert.Equal(Math.Max(0, -x), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.RightStickX, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Right));
        Assert.Equal(Math.Max(0, -y), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.RightStickY, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Up));
        Assert.Equal(Math.Max(0, y), Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.RightStickY, RetroMediaLab.Emulation.Constants.PeripheralControlIds.Down));
        Assert.Equal(1, Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.Home));
        Assert.Equal(1, Value(RetroMediaLab.Emulation.Constants.PeripheralControlIds.Share));
        GameInputPeripheralControlMapper.Map(GameInputLiveState.Empty("device"), sources);
        Assert.Equal(0, sources[PeripheralPhysicalSourceIds.GamepadGuide]);
        Assert.Equal(0, sources[PeripheralPhysicalSourceIds.GamepadShare]);
    }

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
        Assert.Equal(2, values.Count);
        Assert.Equal(0f, values[PeripheralPhysicalSourceIds.GamepadGuide]);
        Assert.Equal(0f, values[PeripheralPhysicalSourceIds.GamepadShare]);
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
