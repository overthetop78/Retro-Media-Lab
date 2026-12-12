using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralConfigurationTests
{
    private static IEmulationPeripheralProcessing C => EmulationSdk.PeripheralProcessing;
    private static IEmulationPeripheralProcessing T => EmulationSdk.PeripheralProcessing;

    [Fact]
    public void SelectionPreservesDisconnectedBindingsAndOriginalConfiguration()
    {
        var port = new EmulationPeripheralPort("Port1", "Port", ["Pad", "Mouse"]) { DefaultPeripheralId = "Pad" };
        var definition = new InputBindingDefinition("A", "A", "Keyboard:A");
        var initial = new EmulationPeripheralConfiguration();
        var configured = C.SetInputBinding(initial, port.Id, "Pad", definition, "Keyboard:B");
        var changed = C.SelectPeripheral(configured, port, "Mouse");
        var disconnected = C.SelectPeripheral(changed, port, null);
        Assert.Equal("Pad", C.GetSelectedPeripheralId(port, initial));
        Assert.Empty(initial.Bindings);
        Assert.Equal("Mouse", C.GetSelectedPeripheralId(port, changed));
        Assert.Null(C.GetSelectedPeripheralId(port, disconnected));
        Assert.Equal("Keyboard:B", C.GetInputBinding(C.GetBindings(disconnected, port.Id, "Pad"), definition));
        var restored = C.SelectPeripheral(disconnected, port, "Pad");
        Assert.Empty(restored.ConnectedPeripherals);
        Assert.Same(configured.Bindings, restored.Bindings);
        Assert.Throws<ArgumentException>(() => C.SelectPeripheral(initial, port, "Other"));
        var fixedPort = port with { FixedPeripheralId = "Pad" };
        Assert.Same(initial, C.SelectPeripheral(initial, fixedPort, "Pad"));
        Assert.Throws<InvalidOperationException>(() => C.SelectPeripheral(initial, fixedPort, null));
    }

    [Fact]
    public void EmptyBindingsRemainDistinctFromDefaultsAndRestoreIsLocal()
    {
        var definition = new InputBindingDefinition("A", "A", "Keyboard:A");
        var initial = new EmulationPeripheralConfiguration();
        var other = C.SetInputBinding(initial, "Port2", "Pad", definition, "Keyboard:B");
        var empty = C.SetInputBinding(other, "Port1", "Pad", definition, string.Empty);
        Assert.Equal(string.Empty, C.GetInputBinding(C.GetBindings(empty, "Port1", "Pad"), definition));
        Assert.Equal("Keyboard:A", C.GetInputBinding(C.GetBindings(initial, "Port1", "Pad"), definition));
        var defaults = C.SetInputBinding(empty, "Port1", "Pad", definition, definition.DefaultBinding);
        Assert.Empty(C.GetBindings(defaults, "Port1", "Pad").InputBindings);
        var restored = C.RestoreDefaults(empty, "Port1", "Pad");
        Assert.False(restored.Bindings.ContainsKey("Port1"));
        Assert.Equal("Keyboard:B", C.GetInputBinding(C.GetBindings(restored, "Port2", "Pad"), definition));
        Assert.True(empty.Bindings.ContainsKey("Port1"));
    }

    [Fact]
    public void AxisAndPointerOverridesRespectDeclaredCapabilities()
    {
        var axis = new EmulationPeripheralAxisDefinition("X", "X", EmulationInputAxisMode.Analog) { DefaultAxisBinding = "Controller:LeftX" };
        var initial = new EmulationPeripheralConfiguration();
        var empty = C.SetAxisBinding(initial, "Port1", "Mouse", axis, new() { AxisBinding = string.Empty, Inverted = true });
        var bindings = C.GetBindings(empty, "Port1", "Mouse");
        Assert.Equal(string.Empty, C.GetAxisBinding(bindings, axis));
        Assert.True(C.IsAxisInverted(bindings, axis));
        Assert.Throws<ArgumentException>(() => C.SetAxisBinding(initial, "Port1", "Mouse", axis with { SupportsInversion = false }, new() { Inverted = true }));
        var defaults = C.SetAxisBinding(empty, "Port1", "Mouse", axis, new() { AxisBinding = axis.DefaultAxisBinding });
        Assert.Empty(C.GetBindings(defaults, "Port1", "Mouse").AxisBindings);
        var mouse = new EmulationPeripheralDefinition("Mouse", "Mouse", []) { DefaultPointerSettings = new() };
        var custom = C.SetPointerSettings(empty, "Port1", mouse, new() { SensitivityPercent = 150 });
        Assert.Equal(150, C.GetPointerSettings(C.GetBindings(custom, "Port1", "Mouse"), mouse)!.SensitivityPercent);
        Assert.Equal(100, C.GetPointerSettings(bindings, mouse)!.SensitivityPercent);
        Assert.Null(C.GetPointerSettings(bindings, mouse with { DefaultPointerSettings = null }));
        Assert.Throws<ArgumentOutOfRangeException>(() => C.SetPointerSettings(initial, "Port1", mouse, new() { SensitivityPercent = 0 }));
        Assert.Throws<InvalidOperationException>(() => C.SetPointerSettings(initial, "Port1", mouse with { DefaultPointerSettings = null }, new()));
    }

    [Fact]
    public void ChildTopologyDisappearsWithoutLosingItsConfiguration()
    {
        var root = new EmulationPeripheralPort("Port1", "Port", ["Tap", "Pad"]) { DefaultPeripheralId = "Tap", ExtensionId = "Extension" };
        var child = new EmulationPeripheralPort("1", "Port", ["Pad"]) { DefaultPeripheralId = "Pad" };
        var tap = new EmulationPeripheralDefinition("Tap", "Tap", []) { ChildPorts = [child] };
        var pad = new EmulationPeripheralDefinition("Pad", "Pad", []);
        var childId = T.CreateChildPortId(root.Id, tap.Id, child.Id);
        var configured = C.SetInputBinding(new(), childId, "Pad", new("A", "A", ""), "Keyboard:A");
        var settings = new EmulationPeripheralSettings([root], [tap, pad], configured);
        var resolved = T.Resolve(settings);
        Assert.Equal(new[] { "Port1", "Port1/Tap/1" }, resolved.Select(item => item.Port.Id));
        Assert.Equal(root.Id, resolved[1].Port.ParentPortId);
        Assert.Equal(root.ExtensionId, resolved[1].Port.ExtensionId);
        Assert.Equal("Keyboard:A", resolved[1].Bindings.InputBindings["A"]);
        var removed = settings with { Configuration = C.SelectPeripheral(configured, root, null) };
        Assert.Single(T.Resolve(removed));
        Assert.Same(configured.Bindings, removed.Configuration.Bindings);
        Assert.Equal(2, T.Resolve(removed with { Configuration = C.SelectPeripheral(removed.Configuration, root, "Tap") }).Count);
        Assert.Equal("Port1/a%2Fb/c%2Fd", T.CreateChildPortId("Port1", "a/b", "c/d"));
    }

    [Fact]
    public void TopologyRejectsInvalidDeclarationsAndRecursiveAdapters()
    {
        var root = new EmulationPeripheralPort("Port1", "Port", ["Tap"]) { DefaultPeripheralId = "Tap" };
        var tap = new EmulationPeripheralDefinition("Tap", "Tap", []) { ChildPorts = [new("1", "Port", ["Tap"]) { DefaultPeripheralId = "Tap" }] };
        var settings = new EmulationPeripheralSettings([root], [tap], new());
        Assert.Throws<InvalidOperationException>(() => T.Resolve(settings));
        tap = tap with { ChildPorts = [] };
        settings = settings with { Peripherals = [tap] };
        Assert.Throws<InvalidOperationException>(() => T.Resolve(settings with { Ports = [root, root] }));
        Assert.Throws<InvalidOperationException>(() => T.Resolve(settings with { Ports = [root with { ParentPortId = "Parent" }] }));
        Assert.Throws<InvalidOperationException>(() => T.Resolve(settings with { Ports = [root with { CompatiblePeripheralIds = ["Unknown"] }] }));
        Assert.Throws<InvalidOperationException>(() => T.Resolve(settings with { Ports = [root with { DefaultPeripheralId = "Other" }] }));
        var unsupported = T.Resolve(settings with { Peripherals = [tap with { IsSupportedByEmulator = false }] });
        Assert.Equal("Tap", unsupported[0].SelectedPeripheralId);
        Assert.Null(unsupported[0].SelectedPeripheral);
    }
}
