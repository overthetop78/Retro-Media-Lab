using System.Windows;
using RetroMediaLab.App.Controllers.Emulation.Input;
using RetroMediaLab.App.Contracts.Emulation.Controllers;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Tests.Interface.Themes;
namespace RetroMediaLab.Tests.Interface.EmulationViews;

[Collection("WPF")]
public sealed class PeripheralSettingsFinalizationTests(StaExecutionScenarios sta)
{
    [Theory]
    [InlineData(true, true, true, 1f)]
    [InlineData(false, true, true, 0f)]
    [InlineData(true, false, true, 0f)]
    [InlineData(true, true, false, 0f)]
    [InlineData(false, false, false, 0f)]
    public void CompositePressureRequiresKeyboardMouseAndController(bool keyboard, bool mouse, bool button, float expected)
    {
        const string binding = "Keyboard:LeftControl+Keyboard:A+Mouse:Left+Controller:pad:ButtonA";
        var keys = new HashSet<EmulationKey> { EmulationKey.A };
        if (keyboard) keys.Add(EmulationKey.LeftControl);
        var controller = EmulationControllerState.Empty with { DeviceId = "pad", Buttons = button ? 1u << 8 : 0u };
        var pointer = EmulationInputSnapshot.Empty.Pointer with { Left = mouse };
        Assert.Equal(expected, EmulationSdk.InputProcessing.InputSourcePressure(binding, EmulationControllerState.Empty,
            [controller], keys, EmulationSdk.InputProcessing.PhysicalMouse(pointer)));
    }

    [Theory]
    [InlineData("first", 1f)]
    [InlineData("second", 0f)]
    public void IndividualMouseBindingsIgnoreAggregateMouseButtons(string deviceId, float expected)
    {
        var active = EmulationInputSnapshot.Empty.Pointer with { DeviceId = "first", Left = true };
        var inactive = EmulationInputSnapshot.Empty.Pointer with { DeviceId = "second", Left = false };
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Pointer = EmulationInputSnapshot.Empty.Pointer with { Left = true },
            Pointers = [active, inactive]
        };
        var mouse = EmulationSdk.InputProcessing.PhysicalMouse(snapshot);
        Assert.Equal(expected, EmulationSdk.InputProcessing.InputSourcePressure(
            "Mouse:" + deviceId + ":Left", EmulationControllerState.Empty, snapshot.Controllers, snapshot.Keys, mouse));
    }
    [Fact]
    public Task ApplyingAnotherConfigurationIdDoesNotReuseLoadedEditors() => sta.Run(() =>
    {
        var manager = new Windows31ModuleInputTests.Manager();
        var controller = manager.CreateController();
        try
        {
            var other = manager.Configuration with { Id = Guid.NewGuid() };
            Assert.Same(other, controller.Apply(other));
            Assert.Null(manager.Applied);
            var sameId = manager.Configuration with { };
            Assert.Same(sameId, controller.Apply(sameId));
            Assert.NotNull(manager.Applied);
        }
        finally { Release(controller); }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task CommandsRemainSelectableWithoutAnyImage(bool hasVisualIds) => sta.Run(() =>
    {
        InputBindingDefinition[] baseDefinitions = [new("base", "Common.Save", "")];
        var choice = new EmulationControllerChoice("custom", "Controllers.Device", "Synthetic controller", baseDefinitions,
            hasVisualIds ? ["unregistered-first", "unregistered-second"] : [], hasVisualIds ? "unregistered-second" : null)
        {
            VisualBindingDefinitions = new Dictionary<string, IReadOnlyList<InputBindingDefinition>>
            {
                ["unregistered-first"] = [new("first-action", "Common.Save", "")],
                ["unregistered-second"] = [new("second-action", "Common.Save", "")]
            }
        };
        var set = new EmulationInputBindingSet(baseDefinitions, new Dictionary<string, string>(), EmulationInputSource.Keyboard);
        var settings = new EmulationInputSettings(null, null, [new(1, [choice], "custom", null, set)]);
        EmulationInputSettings? applied = null;
        var manager = ControlledDependencies.Simulate<IEmulationInputSettingsManager>((method, args) => method.Name switch
        {
            "DescribeInputSettings" => settings,
            "ApplyInputSettings" => Apply((IEmulationConfiguration)args[0]!, (EmulationInputSettings)args[1]!),
            _ => throw new InvalidOperationException(method.Name)
        });
        IEmulationConfiguration Apply(IEmulationConfiguration configuration, EmulationInputSettings value) { applied = value; return configuration; }
        var controller = new EmulationInputSettingsController(manager, []);
        var configuration = new Windows31EmulationViewTests.Configuration("input-view", Guid.NewGuid(), "machine");
        try
        {
            controller.CreateContent(EmulationMachineTab.Controllers, configuration, []);
            var port = Assert.Single(controller.PresentationPorts);
            Assert.Same(choice, port.SelectedControllerChoice);
            Assert.Equal(hasVisualIds ? 2 : 1, port.Visual.Items.Count);
            Assert.Equal(hasVisualIds, port.Visual.IsEnabled);
            Assert.False(port.Visualizer.HasArtwork);
            Assert.Equal(hasVisualIds ? "unregistered-second" : null, port.SelectedVisualId);
            Assert.Equal(hasVisualIds ? "second-action" : "base", Assert.Single(port.Bindings.Rows).Id);
            if (hasVisualIds)
            {
                port.Visual.SelectedItem = port.Visual.Items.Cast<EmulationControllerVisualChoiceView>().Single(item => item.VisualId == "unregistered-first");
                Assert.Equal("first-action", Assert.Single(port.Bindings.Rows).Id);
            }
            controller.Apply(configuration);
            Assert.NotNull(applied);
            Assert.Equal(hasVisualIds ? "unregistered-first" : null, applied.ControllerPorts[0].VisualId);
            Assert.Equal("custom", applied.ControllerPorts[0].SelectedControllerId);
        }
        finally { Release(controller); }
    });

    [Fact]
    public Task BindingsAreRestoredPerPeripheralPortAndConfiguration() => sta.Run(() =>
    {
        InputBindingDefinition[] keypad = [new("key", "Common.Save", "")];
        InputBindingDefinition[] wheel = [new("turn", "Common.Save", "")];
        EmulationControllerChoice[] choices =
        [
            new("keypad", "Common.Save", "Keypad", keypad),
            new("wheel", "Common.Save", "Wheel", wheel)
        ];
        var settings = new EmulationInputSettings(null, null, Enumerable.Range(1, 2).Select(number =>
            new EmulationControllerPort(number, choices, "keypad", null,
                new(keypad, new Dictionary<string, string> { ["key"] = number == 1 ? "Keyboard:A" : "Keyboard:B" },
                    EmulationInputSource.Keyboard))).ToArray());
        var manager = ControlledDependencies.Simulate<IEmulationInputSettingsManager>((method, args) => method.Name switch
        {
            "DescribeInputSettings" => settings,
            "ApplyInputSettings" => Store((IEmulationConfiguration)args[0]!, (EmulationInputSettings)args[1]!),
            _ => throw new InvalidOperationException(method.Name)
        });
        IEmulationConfiguration Store(IEmulationConfiguration configuration, EmulationInputSettings value)
        {
            settings = System.Text.Json.JsonSerializer.Deserialize<EmulationInputSettings>(
                System.Text.Json.JsonSerializer.Serialize(value))!;
            return configuration;
        }
        var configuration = new Windows31EmulationViewTests.Configuration("input-view", Guid.NewGuid(), "machine");
        var controller = new EmulationInputSettingsController(manager, []);
        try
        {
            controller.CreateContent(EmulationMachineTab.Controllers, configuration, []);
            var first = controller.PresentationPorts[0];
            first.Type.SelectedIndex = 1;
            Assert.Equal("turn", Assert.Single(first.Bindings.Rows).Id);
            Assert.Empty(Assert.Single(first.Bindings.Rows).Binding);
            controller.Apply(configuration);
            Assert.DoesNotContain("key", settings.ControllerPorts[0].Bindings.Values.Keys);
            Assert.Equal("Keyboard:A", Assert.Single(settings.ControllerPorts[0].BindingProfiles,
                profile => profile.ControllerId == "keypad").Values["key"]);
            Assert.Equal("Keyboard:B", settings.ControllerPorts[1].Bindings.Values["key"]);
        }
        finally { Release(controller); }
        var restored = new EmulationInputSettingsController(manager, []);
        try
        {
            restored.CreateContent(EmulationMachineTab.Controllers, configuration, []);
            var first = restored.PresentationPorts[0];
            first.Type.SelectedIndex = 0;
            Assert.Equal("Keyboard:A", Assert.Single(first.Bindings.Rows).Binding);
            Assert.Equal("Keyboard:B", Assert.Single(restored.PresentationPorts[1].Bindings.Rows).Binding);
            var other = configuration with { Id = Guid.NewGuid() };
            Assert.Same(other, restored.Apply(other));
        }
        finally { Release(restored); }
    });

    private static void Release(EmulationInputSettingsController controller)
    {
        controller.PresentationKeyboard?.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        controller.PresentationMouse?.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        foreach (var port in controller.PresentationPorts)
        {
            try { port.Visualizer.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent)); }
            finally { port.Bindings.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent)); }
        }
    }
}
