using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Controllers.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.App.Enums.Input;

namespace RetroMediaLab.Tests.Interface.ControllerVisualization;

[Collection("WPF")]
public sealed class PeripheralPreviewPressureTests(StaExecutionScenarios sta)
{
    [Theory]
    [InlineData(PeripheralControlKind.Button, false, true)]
    [InlineData(PeripheralControlKind.Key, false, true)]
    [InlineData(PeripheralControlKind.Switch, false, true)]
    [InlineData(PeripheralControlKind.Button, true, false)]
    [InlineData(PeripheralControlKind.Axis, false, false)]
    [InlineData(PeripheralControlKind.TouchSurface, false, false)]
    [InlineData(PeripheralControlKind.MotionSensor, false, false)]
    public Task ClassificationUsesHardwareKindAndPressureSensitivity(
        PeripheralControlKind kind, bool pressureSensitive, bool digital) => sta.Run(() =>
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var editor = new InputBindingEditor();
        var visualizer = new ControllerVisualizer
        {
            ControlBindings = [new("control", "command")]
        };
        var preview = new EmulationPeripheralPreviewController(editor, visualizer);
        try
        {
            typeof(ControllerVisualizer).GetField("_peripheralDefinition", flags)!.SetValue(visualizer,
                new PeripheralHardwareDefinition("test", "Test", "Test", PeripheralHardwareCategory.Gamepad)
                {
                    Controls = [new("control", new("Control"), kind) { IsPressureSensitive = pressureSensitive }]
                });
            typeof(EmulationPeripheralPreviewController).GetMethod("EnsureCommandClassification", flags)!.Invoke(preview, null);
            var commands = (HashSet<string>)typeof(EmulationPeripheralPreviewController).GetField("_digitalCommands", flags)!.GetValue(preview)!;
            Assert.Equal(digital, commands.Contains("command"));
            Assert.DoesNotContain("missing", commands);
        }
        finally
        {
            preview.Dispose();
            editor.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            visualizer.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        }
    });

    [Fact]
    public Task ClassificationCacheTracksDefinitionsAndBindingsButNotPublishedState() => sta.Run(() =>
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var editor = new InputBindingEditor();
        var visualizer = new ControllerVisualizer();
        var preview = new EmulationPeripheralPreviewController(editor, visualizer);
        var type = typeof(EmulationPeripheralPreviewController);
        var ensure = type.GetMethod("EnsureCommandClassification", flags)!.CreateDelegate<Action>(preview);
        var commands = (HashSet<string>)type.GetField("_digitalCommands", flags)!.GetValue(preview)!;
        var definitionField = typeof(ControllerVisualizer).GetField("_peripheralDefinition", flags)!;
        var definition = new PeripheralHardwareDefinition("test", "Test", "Test", PeripheralHardwareCategory.Gamepad)
        {
            Controls = [new("button", new("Button"), PeripheralControlKind.Button), new("axis", new("Axis"), PeripheralControlKind.Axis)]
        };
        var bindings = new CountingBindings([new("button", "fire"), new("button", "fire"), new("axis", "analog"), new("missing", "unresolved")]);
        try
        {
            visualizer.ControlBindings = bindings;
            definitionField.SetValue(visualizer, definition);
            ensure();
            Assert.Equal("fire", Assert.Single(commands));
            int enumerations = bindings.Enumerations;
            visualizer.SvgState = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["fire"] = 1 } };
            ensure();
            Assert.Equal(enumerations, bindings.Enumerations);

            visualizer.ControlBindings = [new("button", "new-fire"), new("button", "mixed"), new("axis", "mixed")];
            ensure();
            Assert.Equal("new-fire", Assert.Single(commands));
            definitionField.SetValue(visualizer, definition with { Controls = [new("button", new("Pressure"), PeripheralControlKind.Button) { IsPressureSensitive = true }] });
            ensure();
            Assert.Empty(commands);
            definitionField.SetValue(visualizer, null);
            ensure();
            Assert.Empty(commands);
            definitionField.SetValue(visualizer, definition);
            ensure();
            Assert.Equal("new-fire", Assert.Single(commands));
            preview.Dispose();
            Assert.Empty(commands);
            Assert.Null(type.GetField("_classifiedDefinition", flags)!.GetValue(preview));
            Assert.Null(type.GetField("_classifiedBindings", flags)!.GetValue(preview));
        }
        finally
        {
            preview.Dispose();
            editor.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            visualizer.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        }
    });

    private sealed class CountingBindings(IReadOnlyList<PeripheralControlBinding> bindings)
        : IReadOnlyList<PeripheralControlBinding>
    {
        internal int Enumerations { get; private set; }
        public int Count => bindings.Count;
        public PeripheralControlBinding this[int index] => bindings[index];
        public IEnumerator<PeripheralControlBinding> GetEnumerator()
        {
            Enumerations++;
            return bindings.GetEnumerator();
        }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Theory]
    [InlineData("Controller:ButtonA", .5f, false)]
    [InlineData("Controller:ButtonA", .5001f, true)]
    [InlineData("Controller:Axis0Positive", .5f, false)]
    [InlineData("Controller:Axis0Positive", .5001f, true)]
    [InlineData("Controller:LeftStickRight", 14000f, false)]
    [InlineData("Controller:LeftStickRight", 14001f, true)]
    public void FiniteDigitalThresholdsRemainUnchanged(string source, float value, bool expected)
    {
        Assert.Equal(expected, EmulationSdk.InputProcessing.IsControllerSourcePressed(source, EmulationControllerState.Empty, value));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void InvalidAnalogPressureCannotActivateDigitalCommand(float value)
    {
        var controller = EmulationControllerState.Empty with
        {
            Controls = new EmulationControllerControls(new Dictionary<string, float> { ["LeftTrigger"] = value })
        };
        var processing = EmulationSdk.InputProcessing;
        Assert.False(processing.IsControllerSourcePressed("Controller:LeftTrigger", controller));
        Assert.False(processing.IsMappedInputPressed("Controller:LeftTrigger", controller,
            EmulationInputSnapshot.Empty with { Controllers = [controller] }));
        foreach (var source in new[] { "Controller:LeftTrigger", "Controller:ButtonA", "Controller:Axis0Positive", "Controller:LeftStickRight" })
            Assert.False(processing.IsControllerSourcePressed(source, controller, value));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void InvalidGenericAxesCannotBecomeAnActivePressureBeforeSanitization(float value)
    {
        var controller = EmulationControllerState.Empty with
        {
            Controls = new EmulationControllerControls(new Dictionary<string, float> { ["Axis0"] = value })
        };
        Assert.Equal(0f, EmulationSdk.InputProcessing.ControllerSourcePressure("Controller:Axis0Positive", controller));
        Assert.Equal(0f, EmulationSdk.InputProcessing.ControllerSourcePressure("Controller:Axis0Negative", controller));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void InvalidControllerPressureRemainsInactive(float pressure)
    {
        var controller = EmulationControllerState.Empty with
        {
            Controls = new EmulationControllerControls(new Dictionary<string, float> { ["LeftTrigger"] = pressure })
        };
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [controller] };
        var processing = EmulationSdk.InputProcessing;
        Assert.Equal(0f, processing.ControllerSourcePressure("Controller:LeftTrigger", controller));
        Assert.Equal(0f, processing.MappedInputMagnitude("Controller:LeftTrigger", controller, snapshot, 10));
    }

    [Theory]
    [InlineData(float.NaN, 0, 0f)]
    [InlineData(float.PositiveInfinity, 0, 0f)]
    [InlineData(float.NegativeInfinity, 0, 0f)]
    [InlineData(.05f, 10, 0f)]
    [InlineData(.10f, 10, 0f)]
    [InlineData(.35f, 10, .35f)]
    [InlineData(1f, 10, 1f)]
    public void DeadZoneRejectsInvalidPressureWithoutRescaling(float pressure, int deadZone, float expected)
    {
        Assert.Equal(expected, EmulationSdk.InputProcessing.ApplyDeadZone(pressure, deadZone));
    }

    [Theory]
    [InlineData(float.NaN, false, 1)]
    [InlineData(float.NaN, false, -1)]
    [InlineData(float.NaN, true, 1)]
    [InlineData(float.NaN, true, -1)]
    [InlineData(float.PositiveInfinity, false, 1)]
    [InlineData(float.PositiveInfinity, false, -1)]
    [InlineData(float.PositiveInfinity, true, 1)]
    [InlineData(float.PositiveInfinity, true, -1)]
    [InlineData(float.NegativeInfinity, false, 1)]
    [InlineData(float.NegativeInfinity, false, -1)]
    [InlineData(float.NegativeInfinity, true, 1)]
    [InlineData(float.NegativeInfinity, true, -1)]
    public void PreparedAxesRejectInvalidValuesInBothDirections(float value, bool generic, int direction)
    {
        var controller = EmulationControllerState.Empty with
        {
            Controls = new EmulationControllerControls(new Dictionary<string, float> { ["Axis0"] = value })
        };
        var source = new EmulationPeripheralInputSource(EmulationPeripheralInputSourceKind.Controller,
            ControlId: "Axis0Positive", AxisControlId: "Axis0", AxisDirection: direction, IsGenericAxis: generic);
        Assert.Equal(0f, RetroMediaLab.Emulation.Functions.EmulationInputMappingFunctions.PreparedControllerPressure(source, controller));
    }

    [Theory]
    [InlineData(.75f, true, 1, .5f)]
    [InlineData(.25f, true, -1, .5f)]
    [InlineData(.35f, false, 1, .35f)]
    [InlineData(-.35f, false, -1, .35f)]
    [InlineData(float.MaxValue, true, 1, 0f)]
    public void PreparedAxesPreserveFinitePressureAndRejectComputedOverflow(float value, bool generic, int direction, float expected)
    {
        var controller = EmulationControllerState.Empty with
        {
            Controls = new EmulationControllerControls(new Dictionary<string, float> { ["Axis0"] = value })
        };
        var source = new EmulationPeripheralInputSource(EmulationPeripheralInputSourceKind.Controller,
            ControlId: "Axis0Positive", AxisControlId: "Axis0", AxisDirection: direction, IsGenericAxis: generic);
        Assert.Equal(expected, RetroMediaLab.Emulation.Functions.EmulationInputMappingFunctions.PreparedControllerPressure(source, controller));
    }

    [Fact]
    public void PortFallbackAndExplicitSourcesRemainIndependent()
    {
        var first = EmulationControllerState.Empty with { DeviceId = "usb:synthetic:port:1", Controls = new EmulationControllerControls(new Dictionary<string, float> { ["LeftTrigger"] = .15f }) };
        var second = EmulationControllerState.Empty with { DeviceId = "usb:synthetic:port:2", Controls = new EmulationControllerControls(new Dictionary<string, float> { ["LeftTrigger"] = .5f }) };
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [first, second] };
        var fallback = EmulationSdk.InputProcessing.ResolveController(null, snapshot.Controllers, 1);
        Assert.Same(second, fallback);
        var source = EmulationSdk.InputProcessing.ResolveSourceController("Controller:LeftTrigger", snapshot.Controllers, fallback);
        Assert.Equal(.5f, EmulationSdk.InputProcessing.MappedInputMagnitude("Controller:LeftTrigger", source, snapshot, 20));
        source = EmulationSdk.InputProcessing.ResolveSourceController("Controller:usb:synthetic:port:1:LeftTrigger", snapshot.Controllers, fallback);
        Assert.Same(first, source);
        Assert.Equal(0f, EmulationSdk.InputProcessing.MappedInputMagnitude("Controller:usb:synthetic:port:1:LeftTrigger", source, snapshot, 20));
        Assert.Same(EmulationControllerState.Empty, EmulationSdk.InputProcessing.ResolveController("usb:missing", snapshot.Controllers, 1));
    }

    [Theory]
    [InlineData(.05f, 10, 0f)]
    [InlineData(.10f, 10, 0f)]
    [InlineData(.15f, 10, .15f)]
    [InlineData(.50f, 20, .50f)]
    [InlineData(1f, 20, 1f)]
    public void SharedMagnitudeAppliesThresholdWithoutRescaling(float pressure, int deadZone, float expected)
    {
        var controller = EmulationControllerState.Empty with
        {
            DeviceId = "usb:synthetic:port:2",
            Controls = new EmulationControllerControls(new Dictionary<string, float> { ["LeftTrigger"] = pressure })
        };
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [controller] };
        var source = EmulationSdk.InputProcessing.ResolveSourceController("Controller:usb:synthetic:port:2:LeftTrigger", snapshot.Controllers, EmulationControllerState.Empty);
        Assert.Same(controller, source);
        Assert.Equal(expected, EmulationSdk.InputProcessing.MappedInputMagnitude("Controller:usb:synthetic:port:2:LeftTrigger", source, snapshot, deadZone));
        Assert.Equal(pressure, controller.Controls["LeftTrigger"]);
    }

    [Fact]
    public void DigitalCommandsAndMissingExplicitDevicesKeepSdkRules()
    {
        var controller = EmulationControllerState.Empty with { DeviceId = "usb:synthetic:port:1", Buttons = 1u << 8 };
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [controller], Keys = new HashSet<EmulationKey> { EmulationKey.A } };
        Assert.Equal(1, EmulationSdk.InputProcessing.MappedInputMagnitude("Keyboard:A", controller, snapshot, 20));
        Assert.Equal(0, EmulationSdk.InputProcessing.MappedInputMagnitude("Keyboard:B", controller, snapshot, 20));
        Assert.Equal(1, EmulationSdk.InputProcessing.MappedInputMagnitude("Controller:ButtonA", controller, snapshot, 20));
        var missing = EmulationSdk.InputProcessing.ResolveSourceController("Controller:usb:missing:ButtonA", snapshot.Controllers, controller);
        Assert.Same(EmulationControllerState.Empty, missing);
        Assert.Equal(0, EmulationSdk.InputProcessing.MappedInputMagnitude("Controller:usb:missing:ButtonA", missing, snapshot, 20));
    }

    [Fact]
    public Task EachPortSuppliesLiveIndependentSettingsWithoutReplacingItsTimer() => sta.Run(() =>
    {
        var first = new EmulationControllerPortEditor(1, InputCaptureSources.Keyboard, false, "Action", "Search", "test", "test");
        var second = new EmulationControllerPortEditor(2, InputCaptureSources.Keyboard, false, "Action", "Search", "test", "test");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        try
        {
            EmulationPeripheralPreviewController Preview(EmulationControllerPortEditor port) => (EmulationPeripheralPreviewController)typeof(EmulationControllerPortEditor).GetField("_visualizationController", flags)!.GetValue(port)!;
            var one = Preview(first);
            var two = Preview(second);
            var type = typeof(EmulationPeripheralPreviewController);
            Func<int> DeadZone(EmulationPeripheralPreviewController preview) => (Func<int>)type.GetField("_getDeadZonePercent", flags)!.GetValue(preview)!;
            Func<string?> Device(EmulationPeripheralPreviewController preview) => (Func<string?>)type.GetField("_getPhysicalDeviceId", flags)!.GetValue(preview)!;
            var timer = type.GetField("_timer", flags)!.GetValue(two);
            first.DeadZonePercent = 10;
            second.DeadZonePercent = 20;
            second.PhysicalDeviceId = "usb:synthetic:port:2";
            Assert.Equal(10, DeadZone(one)());
            Assert.Equal(20, DeadZone(two)());
            Assert.Null(Device(one)());
            Assert.Equal("usb:synthetic:port:2", Device(two)());
            Assert.Equal(0, type.GetField("_portIndex", flags)!.GetValue(one));
            Assert.Equal(1, type.GetField("_portIndex", flags)!.GetValue(two));
            second.DeadZonePercent = 5;
            second.PhysicalDeviceId = "usb:synthetic:port:3";
            Assert.Equal(5, DeadZone(two)());
            Assert.Equal(10, DeadZone(one)());
            Assert.Equal("usb:synthetic:port:3", Device(two)());
            Assert.Same(timer, type.GetField("_timer", flags)!.GetValue(two));
        }
        finally
        {
            try { first.Dispose(); }
            finally { second.Dispose(); }
        }
    });

    [Theory]
    [InlineData(.35f, .35f)]
    [InlineData(-1f, 0f)]
    [InlineData(2f, 1f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    public void NormalizationPreservesIntermediatePressureAndRejectsInvalidValues(float value, float expected)
    {
        var method = typeof(EmulationPeripheralPreviewController).GetMethod("NormalizeCommandPressure", BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert.Equal(expected, (float)method.Invoke(null, [value])!);
    }

    [Fact]
    public Task EditingBindingsClearsStateAndDisposeDetachesTheEditor() => sta.Run(() =>
    {
        var editor = new InputBindingEditor();
        var visualizer = new ControllerVisualizer();
        editor.SetRows([new InputBindingDefinition("fire", "Common.Save", "")], new Dictionary<string, string> { ["fire"] = "Keyboard:A" });
        var preview = new EmulationPeripheralPreviewController(editor, visualizer);
        var active = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["fire"] = .35f } };
        var clear = typeof(InputBindingEditor).GetMethod("ClearClicked", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var row = Assert.Single(editor.Rows);
        try
        {
            visualizer.SvgState = active;
            clear.Invoke(editor, [new Button { Tag = row }, new RoutedEventArgs()]);
            Assert.Empty(visualizer.SvgState.CommandValues);
            preview.Dispose();
            visualizer.SvgState = active;
            clear.Invoke(editor, [new Button { Tag = row }, new RoutedEventArgs()]);
            Assert.Same(active, visualizer.SvgState);
        }
        finally
        {
            preview.Dispose();
            editor.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            visualizer.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        }
    });
}
