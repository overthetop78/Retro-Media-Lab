using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralEvaluationTests
{
    [Fact]
    public void EmptyAndPartialChordsAreInactiveAndCompleteChordsUseMinimumPressure()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var binding = processing.CompileBinding("Ctrl+Keyboard:A+Controller:pad:LeftStickRight");
        var controller = EmulationControllerState.Empty with { DeviceId = "pad", LeftX = 8192 };
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [controller], Keys = new HashSet<EmulationKey> { EmulationKey.A } };
        Assert.Equal(0f, processing.EvaluateBinding(EmulationPeripheralPreparedBinding.Empty, snapshot));
        Assert.Equal(0f, processing.EvaluateBinding(binding, snapshot));
        snapshot = snapshot with { Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.RightControl } };
        Assert.Equal(8192f / short.MaxValue, processing.EvaluateBinding(binding, snapshot));
        Assert.False(processing.IsPressed(binding, snapshot));
        snapshot = snapshot with { Controllers = [controller with { LeftX = short.MaxValue }] };
        Assert.True(processing.IsPressed(binding, snapshot));
        Assert.Equal(0f, processing.EvaluateBinding(binding, snapshot with { Controllers = [] }));
        Assert.Equal(0f, processing.EvaluateBinding(binding, snapshot with { Controllers = [controller with { DeviceId = "another-pad" }] }));
    }

    [Theory]
    [InlineData("Alt", EmulationKey.LeftAlt)]
    [InlineData("Alt", EmulationKey.RightAlt)]
    [InlineData("Shift", EmulationKey.LeftShift)]
    [InlineData("maj", EmulationKey.RightShift)]
    [InlineData("Control", EmulationKey.LeftControl)]
    [InlineData("ctrl", EmulationKey.RightControl)]
    [InlineData("Keyboard:A", EmulationKey.A)]
    public void KeyboardSourcesUsePreparedKeysAndModifiers(string expression, EmulationKey key)
    {
        var binding = EmulationSdk.PeripheralProcessing.CompileBinding(expression);
        Assert.Equal(1f, EmulationSdk.PeripheralProcessing.EvaluateBinding(binding,
            EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { key } }));
        Assert.Equal(0f, EmulationSdk.PeripheralProcessing.EvaluateBinding(binding, EmulationInputSnapshot.Empty));
    }

    [Theory]
    [InlineData("Left")]
    [InlineData("Right")]
    [InlineData("Middle")]
    [InlineData("XButton1")]
    [InlineData("XButton2")]
    [InlineData("WheelUp")]
    [InlineData("WheelDown")]
    [InlineData("WheelLeft")]
    [InlineData("WheelRight")]
    public void MouseSourcesReadOnlyTheSystemPointer(string command)
    {
        var binding = EmulationSdk.PeripheralProcessing.CompileBinding("Mouse:" + command);
        var pointer = new EmulationPointerState(0, 0, command == "WheelDown" ? -1 : 1, true, true, true, true, true,
            command == "WheelLeft" ? -1 : 1);
        Assert.Equal(1f, EmulationSdk.PeripheralProcessing.EvaluateBinding(binding, EmulationInputSnapshot.Empty with { Pointer = pointer }));
        Assert.Equal(0f, EmulationSdk.PeripheralProcessing.EvaluateBinding(binding, EmulationInputSnapshot.Empty with { Pointers = [pointer] }));
    }

    [Theory]
    [InlineData("LeftStickRight")]
    [InlineData("LeftStickLeft")]
    [InlineData("RightStickUp")]
    [InlineData("RightStickDown")]
    [InlineData("LeftTrigger")]
    [InlineData("ButtonA")]
    [InlineData("Axis0Positive")]
    [InlineData("Axis0Negative")]
    [InlineData("SignedPositive")]
    [InlineData("SignedNegative")]
    public void PreparedControllerPressurePreservesExistingNormalization(string command)
    {
        var controller = EmulationControllerState.Empty with
        {
            DeviceId = "pad", LeftX = 1, RightY = -8192, LeftTrigger = 8192, Buttons = 1u << 8,
            Controls = new(new Dictionary<string, float> { ["Axis0"] = .625f, ["Signed"] = -8192f })
        };
        string expression = "Controller:pad:" + command;
        var binding = EmulationSdk.PeripheralProcessing.CompileBinding(expression);
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [controller] };
        Assert.Equal(EmulationSdk.InputProcessing.ControllerSourcePressure(expression, controller),
            EmulationSdk.PeripheralProcessing.EvaluateBinding(binding, snapshot));
    }
}
