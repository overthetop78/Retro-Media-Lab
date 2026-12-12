using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralBindingTests
{
    private static EmulationPeripheralPreparedPort Prepare(string binding)
    {
        var peripheral = new EmulationPeripheralDefinition("Pad", "Pad", [new("Minus", "Minus", binding), new("Plus", "Plus", "Keyboard:B")])
        {
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Analog) { NegativeCommandId = "Minus", PositiveCommandId = "Plus" }]
        };
        return Assert.Single(EmulationSdk.PeripheralProcessing.Prepare(new(
            [new("Port", "Port", ["Pad"]) { DefaultPeripheralId = "Pad" }], [peripheral], new())));
    }

    [Theory]
    [InlineData("ctrl", EmulationPeripheralInputSourceKind.KeyboardControl)]
    [InlineData("Keyboard:Control", EmulationPeripheralInputSourceKind.KeyboardControl)]
    [InlineData("ALT", EmulationPeripheralInputSourceKind.KeyboardAlt)]
    [InlineData("Shift", EmulationPeripheralInputSourceKind.KeyboardShift)]
    [InlineData("maj", EmulationPeripheralInputSourceKind.KeyboardShift)]
    public void GenericModifiersRemainDistinctFromPhysicalKeys(string expression, EmulationPeripheralInputSourceKind kind)
    {
        Assert.Equal(kind, Assert.Single(Prepare(expression).CompiledInputs["Minus"].Sources).Kind);
        var physical = Assert.Single(Prepare("Keyboard:LeftControl").CompiledInputs["Minus"].Sources);
        Assert.Equal(EmulationPeripheralInputSourceKind.Keyboard, physical.Kind);
        Assert.Equal(EmulationKey.LeftControl, physical.Key);
    }

    [Fact]
    public void ChordsCompileOnceAndAxisDirectionsKeepTheirExpressions()
    {
        var port = Prepare(" Ctrl + Keyboard:A + Mouse:wHeElUp + Controller:pad:ButtonA ");
        var binding = port.CompiledInputs["Minus"];
        Assert.True(binding.IsAssigned);
        Assert.Equal(4, binding.Sources.Count);
        Assert.Equal(EmulationKey.A, binding.Sources[1].Key);
        Assert.Equal("WheelUp", binding.Sources[2].ControlId);
        Assert.Equal("pad", binding.Sources[3].DeviceId);
        Assert.Equal("ButtonA", binding.Sources[3].ControlId);
        Assert.Equal(port.InputBindings["Minus"], port.Axes[0].NegativeBinding);
        Assert.Equal(port.InputBindings["Plus"], port.Axes[0].PositiveBinding);
        Assert.Throws<NotSupportedException>(() => ((IList<EmulationPeripheralInputSource>)binding.Sources).Clear());
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, EmulationPeripheralPreparedBinding>)port.CompiledInputs).Clear());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UnassignedCommandsUseTheSharedEmptyBinding(string expression)
    {
        var compiled = Prepare(expression).CompiledInputs["Minus"];
        Assert.Same(EmulationPeripheralPreparedBinding.Empty, compiled);
        Assert.False(compiled.IsAssigned);
    }

    [Theory]
    [InlineData("Mouse:X")]
    [InlineData("Mouse:MoveRight")]
    [InlineData("Controller:ButtonA")]
    [InlineData("Controller:pad:")]
    [InlineData("NotAKey")]
    [InlineData("Ctrl++Keyboard:A")]
    public void InvalidDigitalSourcesFailDuringPreparation(string expression)
        => Assert.Throws<ArgumentException>(() => Prepare(expression));

    [Theory]
    [InlineData("left", "Left")]
    [InlineData("right", "Right")]
    [InlineData("middle", "Middle")]
    [InlineData("xbutton1", "XButton1")]
    [InlineData("xbutton2", "XButton2")]
    [InlineData("wheelup", "WheelUp")]
    [InlineData("wheeldown", "WheelDown")]
    [InlineData("wheelleft", "WheelLeft")]
    [InlineData("wheelright", "WheelRight")]
    public void MouseButtonNamesAreCanonicalized(string expression, string expected)
    {
        var source = Assert.Single(Prepare("Mouse:" + expression).CompiledInputs["Minus"].Sources);
        Assert.Equal(EmulationPeripheralInputSourceKind.MouseButton, source.Kind);
        Assert.Equal(expected, source.ControlId);
    }
}
