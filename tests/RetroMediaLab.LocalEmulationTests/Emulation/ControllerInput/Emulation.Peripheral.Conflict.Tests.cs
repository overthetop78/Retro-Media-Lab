using RetroMediaLab.App.Functions.Input.Bindings;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralConflictTests
{
    private static EmulationPeripheralDefinition Device(string id, string binding, EmulationControllerCategory category = EmulationControllerCategory.Gamepad)
        => new(id, id, [new("A", "A", binding)]) { Category = category };

    private static EmulationPeripheralSettings Settings(params EmulationPeripheralDefinition[] devices)
        => new(devices.Select((device, index) => new EmulationPeripheralPort("Port" + index, "Port", [device.Id])
        {
            DefaultPeripheralId = device.Id
        }).ToArray(), devices, new());

    [Fact]
    public void DefaultsConflictAcrossPortsAndBothTargetsAreReported()
    {
        var result = EmulationPeripheralBindingValidationFunctions.Validate(Settings(Device("First", "Keyboard:A"), Device("Second", "Keyboard:A")), []);
        Assert.Equal(2, result.Count);
        Assert.All(result, item => Assert.Equal(EmulationPeripheralBindingConflictKind.Duplicate, item.Kind));
        Assert.Equal(result[0].Target, result[1].OtherTarget);
        Assert.Equal(result[1].Target, result[0].OtherTarget);
    }

    [Fact]
    public void TwoCommandsOnTheSamePortAlsoConflict()
    {
        var device = new EmulationPeripheralDefinition("Pad", "Pad", [new("A", "A", "Controller:pad:ButtonA"), new("B", "B", "Controller:pad:ButtonA")]);
        Assert.Equal(2, EmulationPeripheralBindingValidationFunctions.Validate(Settings(device), []).Count);
    }

    [Theory]
    [InlineData(EmulationControllerCategory.Gamepad)]
    [InlineData(EmulationControllerCategory.Joystick)]
    [InlineData(EmulationControllerCategory.FlightSimulation)]
    [InlineData(EmulationControllerCategory.RacingSimulation)]
    public void KeyboardCanShareAKeyWithTheDeclaredControllerCategories(EmulationControllerCategory category)
    {
        var settings = Settings(Device("Keyboard", "Keyboard:Z", EmulationControllerCategory.Keyboard), Device("Pad", "Keyboard:Z", category));
        Assert.Empty(EmulationPeripheralBindingValidationFunctions.Validate(settings, []));
    }

    [Fact]
    public void DistinctPhysicalControllersDoNotConflict()
        => Assert.Empty(EmulationPeripheralBindingValidationFunctions.Validate(Settings(Device("First", "Controller:one:ButtonA"), Device("Second", "Controller:two:ButtonA")), []));

    [Fact]
    public void FullAxisConflictsWithItsDirectionIncludingInsideAChord()
    {
        var axis = Device("Axis", "") with
        {
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Analog) { DefaultAxisBinding = "Controller:pad:LeftStickX" }]
        };
        var result = EmulationPeripheralBindingValidationFunctions.Validate(Settings(axis, Device("Direction", "Ctrl+Controller:pad:LeftStickRight")), []);
        Assert.Equal(2, result.Count);
        Assert.Contains(result, item => item.Target.IsAxis);
        Assert.Contains(result, item => !item.Target.IsAxis);
    }

    [Fact]
    public void ReservedDefaultsAndWindowsShortcutsAreReported()
    {
        var result = EmulationPeripheralBindingValidationFunctions.Validate(Settings(Device("Pad", "Keyboard:F5")), ["Keyboard:F5"]);
        var reserved = Assert.Single(result);
        Assert.Equal(EmulationPeripheralBindingConflictKind.Reserved, reserved.Kind);
        Assert.Equal("Keyboard:F5", reserved.ReservedBinding);
        result = EmulationPeripheralBindingValidationFunctions.Validate(Settings(Device("Pad", "Alt+Tab")), []);
        Assert.Contains(result, item => item.Kind == EmulationPeripheralBindingConflictKind.Reserved);
    }

    [Fact]
    public void DisconnectedAndUnassignedCommandsAreIgnoredButInvalidSyntaxIsReported()
    {
        var settings = Settings(Device("First", "Keyboard:A"), Device("Second", "Keyboard:A"), Device("Empty", ""), Device("Bad", "Mouse:MoveRight"));
        settings = settings with { Configuration = EmulationSdk.PeripheralProcessing.SelectPeripheral(settings.Configuration, settings.Ports[1], null) };
        var result = EmulationPeripheralBindingValidationFunctions.Validate(settings, []);
        var invalid = Assert.Single(result);
        Assert.Equal(EmulationPeripheralBindingConflictKind.Invalid, invalid.Kind);
        Assert.Equal("Bad", invalid.Target.PeripheralId);
    }

    [Fact]
    public void DisabledSystemPointerIsExcludedFromConflicts()
    {
        var device = Device("Mouse", "") with
        {
            DefaultPointerSettings = new() { UseSystemPointer = false },
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Relative) { DefaultAxisBinding = "Mouse:X" }]
        };
        var second = device with { Id = "OtherMouse" };
        Assert.Empty(EmulationPeripheralBindingValidationFunctions.Validate(Settings(device, second), []));
        var active = device with { DefaultPointerSettings = new() };
        Assert.Equal(2, EmulationPeripheralBindingValidationFunctions.Validate(Settings(active, active with { Id = "OtherMouse" }), []).Count);
    }
}
