using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralAuditTests
{
    [Fact]
    public void ConnectorDescriptionIsIndependentAndHotSwapRequiresOptIn()
    {
        var port = new EmulationPeripheralPort("Serial", "Serial", []) { ConnectorId = "Serial9", Direction = EmulationPeripheralDirection.Bidirectional };
        Assert.Equal("Serial9", port.ConnectorId);
        Assert.Equal(EmulationPeripheralDirection.Bidirectional, port.Direction);
        Assert.False(port.SupportsHotSwap);
    }

    [Fact]
    public void EmptyConfigurationsAndSharedBindingsCannotBeMutated()
    {
        var configuration = new EmulationPeripheralConfiguration();
        var first = EmulationSdk.PeripheralProcessing.GetBindings(configuration, "One", "Pad");
        var second = EmulationSdk.PeripheralProcessing.GetBindings(configuration, "Two", "Pad");
        Assert.Same(first, second);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)first.InputBindings).Add("A", "Keyboard:A"));
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, EmulationPeripheralAxisBinding>)first.AxisBindings).Add("X", new()));
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, EmulationControllerOutputBinding>)first.OutputBindings).Add("Motor", new("pad", EmulationControllerMotor.LowFrequency)));
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string?>)configuration.ConnectedPeripherals).Add("Port", "Pad"));
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, IReadOnlyDictionary<string, EmulationPeripheralBindings>>)configuration.Bindings).Add("Port", new Dictionary<string, EmulationPeripheralBindings>()));
    }

    [Fact]
    public void RootIdentifiersCannotImpersonateGeneratedChildrenAndFreePortsShareEmptyBindings()
    {
        var settings = new EmulationPeripheralSettings([new("Root/Tap/1", "Port", [])], [], new());
        Assert.Throws<ArgumentException>(() => EmulationSdk.PeripheralProcessing.Resolve(settings));
        var resolved = EmulationSdk.PeripheralProcessing.Resolve(settings with { Ports = [new("One", "Port", []), new("Two", "Port", [])] });
        Assert.Same(resolved[0].Bindings, resolved[1].Bindings);
    }

    [Fact]
    public void MainPhysicalIdPrecedesAliasesAndAxisDirectionsAreCompiled()
    {
        var source = EmulationSdk.PeripheralProcessing.ResolveAxisSource("Controller:pad:Axis0")!.Value;
        Assert.True(source.NegativeInput.IsAssigned);
        Assert.True(source.PositiveInput.IsAssigned);
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Controllers = [EmulationControllerState.Empty with { DeviceId = "other", AlternateDeviceIds = ["pad"], Controls = new(new Dictionary<string, float> { ["Axis0"] = 0 }) },
                           EmulationControllerState.Empty with { DeviceId = "pad", Controls = new(new Dictionary<string, float> { ["Axis0"] = 1 }) }]
        };
        Assert.Equal(1f, EmulationSdk.PeripheralProcessing.ReadAxis(source, snapshot));
        Assert.Equal(-1f, EmulationSdk.PeripheralProcessing.ReadAxis(source, snapshot with { Controllers = [snapshot.Controllers[0]] }));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void NonFiniteAnalogValuesDoNotContaminateCommands(float value)
    {
        var binding = EmulationSdk.PeripheralProcessing.CompileBinding("Controller:pad:Axis0Positive");
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [EmulationControllerState.Empty with
        {
            DeviceId = "pad", Controls = new(new Dictionary<string, float> { ["Axis0"] = value })
        }] };
        Assert.True(float.IsFinite(EmulationSdk.PeripheralProcessing.EvaluateBinding(binding, snapshot)));
        if (float.IsNaN(value)) Assert.False(EmulationSdk.PeripheralProcessing.IsPressed(binding, snapshot));
    }

    private static EmulationPeripheralSettings AbsoluteSettings(int sensitivity)
    {
        var peripheral = new EmulationPeripheralDefinition("Pointer", "Pointer", [])
        {
            DefaultPointerSettings = new() { SensitivityPercent = sensitivity },
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Absolute) { DefaultAxisBinding = "Mouse:X" }]
        };
        return new([new("Port", "Port", ["Pointer"]) { DefaultPeripheralId = "Pointer" }], [peripheral], new());
    }

    [Fact]
    public void AbsolutePointingKeepsRawMovementForTheHardwareConsumer()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(processing.Prepare(AbsoluteSettings(100)));
        processing.Project(frame, EmulationInputSnapshot.Empty with { Pointer = new(17, 0, 0, false, false, false) });
        Assert.Equal(17, frame.Ports[0].ConsumeMovement("X"));
        Assert.Equal(0f, frame.Ports[0].GetAxis("X"));
    }

    [Fact]
    public void ExtremePointerMovementsDoNotOverflowThePendingDelta()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(processing.Prepare(AbsoluteSettings(int.MaxValue)));
        processing.Project(frame, EmulationInputSnapshot.Empty with { Pointer = new(int.MaxValue, 0, 0, false, false, false) });
        Assert.Equal(int.MaxValue, frame.Ports[0].ConsumeMovement("X"));
        processing.Project(frame, EmulationInputSnapshot.Empty with { Pointer = new(int.MinValue, 0, 0, false, false, false) });
        Assert.Equal(int.MinValue, frame.Ports[0].ConsumeMovement("X"));
        processing.Project(frame, EmulationInputSnapshot.Empty);
        Assert.Equal(0, frame.Ports[0].ConsumeMovement("X"));
    }

    [Fact]
    public void RecompiledEquivalentControllerAxesKeepTheExistingState()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var settings = AbsoluteSettings(100);
        var peripheral = settings.Peripherals[0] with
        {
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Analog) { DefaultAxisBinding = "Controller:pad:Axis0" }]
        };
        settings = settings with { Peripherals = [peripheral] };
        var first = processing.CreateFrameState(processing.Prepare(settings));
        var rebuilt = processing.Prepare(settings);
        Assert.NotSame(first.Ports[0].Prepared.Axes[0].ControllerSource!.Value.PositiveInput, rebuilt[0].Axes[0].ControllerSource!.Value.PositiveInput);
        var updated = processing.UpdateFrameState(first, rebuilt);
        Assert.Same(first.Ports[0], updated.Ports[0]);
    }

    [Fact]
    public void AnalogSystemMouseSourceIsInvalidInBothPreparationAndConflictValidation()
    {
        var settings = AbsoluteSettings(100);
        settings = settings with { Peripherals = [settings.Peripherals[0] with
        {
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Analog) { DefaultAxisBinding = "Mouse:X" }]
        }] };
        Assert.Throws<InvalidOperationException>(() => EmulationSdk.PeripheralProcessing.Prepare(settings));
        var invalid = Assert.Single(EmulationSdk.PeripheralProcessing.ValidateBindings(settings, [], (first, second) => first == second));
        Assert.Equal(EmulationPeripheralBindingConflictKind.Invalid, invalid.Kind);
    }
}
