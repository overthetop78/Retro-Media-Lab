using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralHotSwapTests
{
    private static EmulationPeripheralSettings Settings()
    {
        var mouse = new EmulationPeripheralDefinition("Mouse", "Mouse", [new("Click", "Click", "Keyboard:A")])
        {
            DefaultPointerSettings = new(),
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Relative) { DefaultAxisBinding = "Mouse:X" }]
        };
        return new([new("Port1", "Port", ["Mouse"]) { DefaultPeripheralId = "Mouse" },
                    new("Port2", "Port", ["Mouse"]) { DefaultPeripheralId = "Mouse" }], [mouse], new());
    }

    private static EmulationInputSnapshot Input(int movement) => EmulationInputSnapshot.Empty with
    {
        Pointer = new(movement, 0, 0, false, false, false),
        Keys = new HashSet<EmulationKey> { EmulationKey.A }
    };

    [Fact]
    public void MovementsAccumulateUntilConsumedOncePerPort()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(processing.Prepare(Settings()));
        processing.Project(frame, Input(3));
        processing.Project(frame, Input(5));
        Assert.Equal(8, frame.Ports[0].GetMovement("X"));
        Assert.Equal(8, frame.Ports[0].ConsumeMovement(frame.Ports[0].GetAxisIndex("X")));
        Assert.Equal(0, frame.Ports[0].ConsumeMovement("X"));
        Assert.Equal(8, frame.Ports[1].ConsumeMovement("X"));
        Assert.Equal(0, frame.Ports[0].ConsumeMovement(-1));
        Assert.Equal(0, frame.Ports[0].ConsumeMovement("Missing"));
        processing.Project(frame, Input(int.MaxValue));
        processing.Project(frame, Input(5));
        Assert.Equal(int.MaxValue, frame.Ports[0].ConsumeMovement("X"));
        processing.Project(frame, Input(int.MinValue));
        processing.Project(frame, Input(-5));
        Assert.Equal(int.MinValue, frame.Ports[0].ConsumeMovement("X"));
    }

    [Fact]
    public void RebuiltEquivalentCollectionsAndReorderedPortsKeepTheirStates()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(processing.Prepare(Settings()));
        processing.Project(frame, Input(3));
        var updated = processing.UpdateFrameState(frame, processing.Prepare(Settings()));
        Assert.Same(frame.Ports[0], updated.Ports[0]);
        Assert.Same(frame.Ports[1], updated.Ports[1]);
        Assert.Equal(3, updated.Ports[0].GetMovement("X"));
        var reversed = processing.UpdateFrameState(updated, processing.Prepare(Settings()).Reverse().ToArray());
        Assert.Same(updated.GetPort("Port1"), reversed.GetPort("Port1"));
        Assert.Same(updated.GetPort("Port2"), reversed.Ports[0]);
        Assert.True(reversed.GetPort("Port1")!.IsPressed("Click"));
    }

    [Fact]
    public void ChangedBindingsReplaceAndNeutralizeOnlyTheChangedPort()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var settings = Settings();
        var frame = processing.CreateFrameState(processing.Prepare(settings));
        processing.Project(frame, Input(5));
        var changed = settings with { Configuration = processing.SetInputBinding(settings.Configuration,
            "Port1", "Mouse", settings.Peripherals[0].InputDefinitions[0], "Keyboard:B") };
        var updated = processing.UpdateFrameState(frame, processing.Prepare(changed));
        Assert.NotSame(frame.Ports[0], updated.Ports[0]);
        Assert.Same(frame.Ports[1], updated.Ports[1]);
        Assert.False(frame.Ports[0].IsPressed("Click"));
        Assert.Equal(0, frame.Ports[0].ConsumeMovement("X"));
        Assert.Equal(5, updated.Ports[1].ConsumeMovement("X"));
        Assert.False(updated.Ports[0].IsPressed("Click"));
    }

    [Fact]
    public void ReplacementAndRemovedAdapterChildrenAreNeutralized()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var settings = Settings();
        var tap = new EmulationPeripheralDefinition("Tap", "Tap", [])
        {
            ChildPorts = [new("1", "Port", ["Mouse"]) { DefaultPeripheralId = "Mouse" }]
        };
        settings = settings with
        {
            Ports = [settings.Ports[0] with { CompatiblePeripheralIds = ["Mouse", "Tap"], DefaultPeripheralId = "Tap" }, settings.Ports[1]],
            Peripherals = [settings.Peripherals[0], tap]
        };
        var frame = processing.CreateFrameState(processing.Prepare(settings));
        processing.Project(frame, Input(5));
        var child = frame.GetPort("Port1/Tap/1")!;
        var updatedSettings = settings with { Configuration = processing.SelectPeripheral(settings.Configuration, settings.Ports[0], "Mouse") };
        var updated = processing.UpdateFrameState(frame, processing.Prepare(updatedSettings));
        Assert.Null(updated.GetPort(child.PortId));
        Assert.False(child.IsPressed("Click"));
        Assert.Equal(0, child.ConsumeMovement("X"));
        Assert.Equal("Mouse", updated.GetPort("Port1")!.PeripheralId);
        Assert.NotSame(frame.GetPort("Port1"), updated.GetPort("Port1"));
        Assert.Same(frame.GetPort("Port2"), updated.GetPort("Port2"));
    }

    [Fact]
    public void PointerSettingsChangesClearFractionalState()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var settings = Settings();
        var mouse = settings.Peripherals[0] with
        {
            DefaultPointerSettings = new() { SensitivityPercent = 1 },
            AxisDefinitions = [new("X", "X", EmulationInputAxisMode.Absolute) { DefaultAxisBinding = "Mouse:X" }]
        };
        settings = settings with { Peripherals = [mouse] };
        var frame = processing.CreateFrameState(processing.Prepare(settings));
        processing.Project(frame, Input(99));
        Assert.Equal(0, frame.Ports[0].GetMovement("X"));
        settings = settings with { Configuration = processing.SetPointerSettings(settings.Configuration, "Port1", mouse, new() { SensitivityPercent = 2 }) };
        var updated = processing.UpdateFrameState(frame, processing.Prepare(settings));
        Assert.Equal(0f, frame.Ports[0].GetAxis("X"));
        Assert.Equal(0f, updated.Ports[0].GetAxis("X"));
        Assert.Same(frame.Ports[1], updated.Ports[1]);
        processing.Project(updated, Input(1));
        Assert.Equal(0, updated.Ports[0].GetMovement("X"));
        Assert.Equal(1, updated.Ports[1].ConsumeMovement("X"));
    }
}
