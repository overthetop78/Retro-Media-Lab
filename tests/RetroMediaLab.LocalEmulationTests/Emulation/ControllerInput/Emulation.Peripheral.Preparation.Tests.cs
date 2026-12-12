using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralPreparationTests
{
    [Fact]
    public void PreparationKeepsOnlyActiveSupportedPortsAndDeclaredBindings()
    {
        var inputs = new Dictionary<string, string> { ["Minus"] = "", ["Hidden"] = "Keyboard:H" };
        var outputs = new Dictionary<string, EmulationControllerOutputBinding>
        {
            ["Motor"] = new("pad", EmulationControllerMotor.LowFrequency),
            ["Hidden"] = new("other", EmulationControllerMotor.HighFrequency)
        };
        var bindings = new EmulationPeripheralBindings { InputBindings = inputs, OutputBindings = outputs };
        var configuration = EmulationSdk.PeripheralProcessing.SetBindings(new(), "Port", "Pad", bindings);
        configuration = EmulationSdk.PeripheralProcessing.SetBindings(configuration, "Port", "Inactive", new());
        var pad = new EmulationPeripheralDefinition("Pad", "Pad", [new("Minus", "Minus", "Keyboard:A"), new("Plus", "Plus", "Keyboard:B")])
        {
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Analog)
            {
                NegativeCommandId = "Minus", PositiveCommandId = "Plus", DefaultAxisBinding = "Controller:pad:LeftStickX"
            }],
            OutputDefinitions = [new("Motor", "Motor")]
        };
        var settings = new EmulationPeripheralSettings(
            [new("Port", "Port", ["Pad"]) { DefaultPeripheralId = "Pad" }, new("Empty", "Empty", ["Pad"]),
             new("Unsupported", "Unsupported", ["Other"]) { DefaultPeripheralId = "Other" }],
            [pad, new("Other", "Other", []) { IsSupportedByEmulator = false }], configuration);
        var prepared = Assert.Single(EmulationSdk.PeripheralProcessing.Prepare(settings));
        Assert.Equal("Port", prepared.PortId);
        Assert.Equal("", prepared.InputBindings["Minus"]);
        Assert.Equal("Keyboard:B", prepared.InputBindings["Plus"]);
        Assert.False(prepared.InputBindings.ContainsKey("Hidden"));
        Assert.Single(prepared.OutputBindings);
        Assert.Equal(outputs["Motor"], prepared.OutputBindings["Motor"]);
        var axis = Assert.Single(prepared.Axes);
        Assert.Equal("", axis.NegativeBinding);
        Assert.Equal("Keyboard:B", axis.PositiveBinding);
        Assert.Equal("pad", axis.ControllerSource!.Value.DeviceId);
        Assert.Null(axis.SystemPointerSource);
        Assert.Null(prepared.PointerSettings);
        inputs["Minus"] = "Keyboard:C";
        outputs.Clear();
        Assert.Equal("", prepared.InputBindings["Minus"]);
        Assert.Single(prepared.OutputBindings);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)prepared.InputBindings).Add("New", ""));
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, EmulationControllerOutputBinding>)prepared.OutputBindings).Clear());
        Assert.True(configuration.Bindings["Port"].ContainsKey("Inactive"));
    }

    [Theory]
    [InlineData(true, "Mouse:X")]
    [InlineData(false, null)]
    public void SystemPointerSourceHonorsExplicitPointerSettings(bool enabled, string? expected)
    {
        var pointer = new EmulationPeripheralDefinition("Pointer", "Pointer", [])
        {
            DefaultPointerSettings = new(),
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Relative) { DefaultAxisBinding = "Mouse:X" }]
        };
        var configuration = EmulationSdk.PeripheralProcessing.SetPointerSettings(new(), "Port", pointer,
            new() { UseSystemPointer = enabled, SensitivityPercent = 75 });
        var settings = new EmulationPeripheralSettings([new("Port", "Port", ["Pointer"]) { DefaultPeripheralId = "Pointer" }], [pointer], configuration);
        var prepared = Assert.Single(EmulationSdk.PeripheralProcessing.Prepare(settings));
        Assert.Equal(expected, Assert.Single(prepared.Axes).SystemPointerSource);
        Assert.Null(prepared.Axes[0].ControllerSource);
        Assert.Equal(75, prepared.PointerSettings!.SensitivityPercent);
    }

    [Theory]
    [InlineData("Mouse:X", null)]
    [InlineData("Keyboard:A", null)]
    [InlineData(null, "Missing")]
    public void InvalidAxisDeclarationsAreRejected(string? source, string? direction)
    {
        var peripheral = new EmulationPeripheralDefinition("Pad", "Pad", [])
        {
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Analog) { DefaultAxisBinding = source, NegativeCommandId = direction }]
        };
        var settings = new EmulationPeripheralSettings([new("Port", "Port", ["Pad"]) { DefaultPeripheralId = "Pad" }], [peripheral], new());
        Assert.Throws<InvalidOperationException>(() => EmulationSdk.PeripheralProcessing.Prepare(settings));
    }

    [Fact]
    public void ExplicitEmptyAxisAndInversionSurvivePreparation()
    {
        var axis = new EmulationPeripheralAxisDefinition("X", "X", EmulationInputAxisMode.Analog) { DefaultAxisBinding = "Controller:pad:LeftStickX" };
        var pad = new EmulationPeripheralDefinition("Pad", "Pad", []) { AxisDefinitions = [axis] };
        var configuration = EmulationSdk.PeripheralProcessing.SetAxisBinding(new(), "Port", "Pad", axis, new() { AxisBinding = "", Inverted = true });
        var settings = new EmulationPeripheralSettings([new("Port", "Port", ["Pad"]) { DefaultPeripheralId = "Pad" }], [pad], configuration);
        var prepared = Assert.Single(Assert.Single(EmulationSdk.PeripheralProcessing.Prepare(settings)).Axes);
        Assert.True(prepared.Inverted);
        Assert.Null(prepared.ControllerSource);
        Assert.Null(prepared.SystemPointerSource);
    }
}
