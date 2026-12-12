using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using System.Reflection;
using System.Runtime.InteropServices;
using RetroMediaLab.App.Functions.Input.Bindings;
using RetroMediaLab.App.Functions.Input.Controllers;
using RetroMediaLab.App.Services.Input.GameInput;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Tests.Interface.DeviceSettingsViews;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralGenericAxesTests
{
    [Fact]
    public void MissingLabelsDoNotHideRealAxesOrButtons()
    {
        var info = new GameInputControllerInfo { AxisCount = 3, ButtonCount = 5 };
        var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<GameInputControllerInfo>());
        try
        {
            Marshal.StructureToPtr(info, pointer, false);
            var controls = (IReadOnlyList<GameInputControlDescriptor>)typeof(GameInputDeviceInspector)
                .GetMethod("ReadControls", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [pointer])!;
            Assert.Equal(new[] { 0, 1, 2 }, controls.Where(item => item.Type == GameInputControlType.Axis).Select(item => item.Index));
            Assert.Equal(5, controls.Count(item => item.Type == GameInputControlType.Button));
            Assert.All(controls, item => Assert.Equal(GameInputLabel.None, item.Label));
        }
        finally { Marshal.FreeHGlobal(pointer); }
    }

    [Fact]
    public void AxisChoicesUseOnlyAdvertisedPhysicalIndexesEvenOnAGamepad()
    {
        var device = DeviceListScenarios.Device("pad");
        var source = new DeviceListScenarios.Source { Devices = [device with
        {
            Controls = [new(GameInputControlType.Axis, 2, GameInputLabel.None), new(GameInputControlType.Axis, 17, GameInputLabel.None),
                new(GameInputControlType.Button, 1, GameInputLabel.None)]
        }] };
        var choices = EmulationPeripheralAxisChoicesFunctions.ReadChoices(source, new("X", "X", EmulationInputAxisMode.Analog), null, "Controller:missing:Axis203");
        Assert.Equal(new string?[] { null, "", "Controller:pad:Axis2", "Controller:pad:Axis17", "Controller:missing:Axis203" }, choices.Select(item => item.Binding));
        Assert.Equal("missing", choices[^1].DeviceId);
        Assert.Equal(1, source.Started);
    }

    [Fact]
    public void KeyboardSharingAlsoAppliesToPointingPeripherals()
    {
        var keyboard = new EmulationPeripheralDefinition("Keyboard", "Keyboard", [new("A", "A", "Keyboard:A")]) { Category = EmulationControllerCategory.Keyboard };
        var mouse = new EmulationPeripheralDefinition("Mouse", "Mouse", [new("Click", "Click", "Keyboard:A")]) { Category = EmulationControllerCategory.Mouse };
        var settings = new EmulationPeripheralSettings([new("Keys", "Keys", ["Keyboard"]) { DefaultPeripheralId = "Keyboard" },
            new("Pointer", "Pointer", ["Mouse"]) { DefaultPeripheralId = "Mouse" }], [keyboard, mouse], new());
        Assert.Empty(EmulationPeripheralBindingValidationFunctions.Validate(settings, []));
        settings = settings with { Peripherals = [keyboard, mouse with { DefaultPointerSettings = new(), AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Relative) { DefaultAxisBinding = "Mouse:X" }] }] };
        Assert.Empty(EmulationPeripheralBindingValidationFunctions.Validate(settings, []));
    }
}
