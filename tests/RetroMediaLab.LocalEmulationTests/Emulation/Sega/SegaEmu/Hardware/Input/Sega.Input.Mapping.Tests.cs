using System.IO;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Functions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu.Hardware.Input;

public sealed partial class SegaInputHostRouteTests
{
    [Fact]
    public void MouseButtonCapturePreservesTheIdentifiedPhysicalSource()
    {
        var pointers = new[]
        {
            new EmulationPointerState(0, 0, 0, false, false, false) { DeviceId = "mouse.a" },
            new EmulationPointerState(0, 0, 0, true, false, false) { DeviceId = "mouse.b" }
        };
        Assert.Equal("Mouse:mouse.b:Left", RetroMediaLab.App.Controllers.Emulation.Input.InputBindingCapture.QualifyMouseSource("Mouse:Left", pointers));
        var snapshot = EmulationInputSnapshot.Empty with { Pointers = pointers };
        Assert.True(EmulationSdk.InputProcessing.IsMappedInputPressed("Mouse:mouse.b:Left", EmulationControllerState.Empty, snapshot));
        Assert.False(EmulationSdk.InputProcessing.IsMappedInputPressed("Mouse:mouse.a:Left", EmulationControllerState.Empty, snapshot));
    }

    [Fact]
    public void KeyboardCommandsUseOnlyTheirAssignedSources()
    {
        var settings = new Dictionary<string, string> { [nameof(EmulationKey.A)] = "Controller:ButtonA" };
        var input = EmulationInputSnapshot.Empty with
        {
            Keys = new HashSet<EmulationKey> { EmulationKey.B },
            Controllers = [EmulationControllerState.Empty with { Buttons = 1u << 8 }]
        };
        Assert.Equal(new[] { EmulationKey.A }, EmulationSdk.InputProcessing.MapKeyboardAssignments(input, settings));
        Assert.Empty(EmulationSdk.InputProcessing.MapKeyboardAssignments(input, new Dictionary<string, string>()));
        var configuration = CoreSettingsFunctions.Configure(new("Sc3000", "segaemu"));
        Assert.Contains(InputSettingsFunctions.Describe(configuration).Keyboard!.Definitions, key => key.Id == nameof(EmulationKey.A));
    }

    [Fact]
    public void ResolvedPointersSurviveTheCoreProtocolAndAreConsumedPerPort()
    {
        var controllers = Enumerable.Range(0, 12).Select(index => EmulationControllerState.Empty with
            { Pointer = new(index, -index, index, index == 0, index == 1, index == 2) }).ToArray();
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            EmulationSdk.HostProtocol.WriteInput(writer, EmulationInputSnapshot.Empty with { Controllers = controllers });
        stream.Position = 0;
        EmulationInputSnapshot read;
        using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true)) read = EmulationSdk.HostProtocol.ReadInput(reader, nameof(SegaInputHostRouteTests));
        Assert.Equal(controllers.Select(item => item.Pointer), read.Controllers.Select(item => item.Pointer));
        var accumulator = EmulationSdk.InputProcessing.CreateInputAccumulator();
        accumulator.Update(read);
        accumulator.Update(read);
        Assert.Equal(22, accumulator.Consume().Controllers[11].Pointer!.DeltaX);
        Assert.Equal(0, accumulator.Consume().Controllers[11].Pointer!.DeltaX);
    }

    [Fact]
    public void PermanentSocketIdsDoNotDependOnVisibleAdaptersAndHiddenBindingsSurvive()
    {
        var binding = new ControllerBinding(10, PeripheralCategory.SegaMegaDriveSixButton, "host-a",
            new Dictionary<string, string> { ["Y"] = "Keyboard:A" });
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu",
            Options: new Dictionary<string, string> { [StorageSettingsFunctionsConstants.JCartEnabledOption] = bool.TrueString },
            Input: new(Controllers: [binding])));
        Assert.Equal(new[] { 10, 11 }, SegaInputTopology.Ports(configuration).Where(port => port.Parent == SegaInputTopology.JCartParent).Select(port => port.Index));
        var combined = configuration with { Input = configuration.Input! with { Controllers = [new(0, PeripheralCategory.SegaTeamPlayer), binding] } };
        Assert.Equal(new[] { 10, 11 }, SegaInputTopology.Ports(combined).Where(port => port.Parent == SegaInputTopology.JCartParent).Select(port => port.Index));
        Assert.Throws<ArgumentException>(() => SegaInputTopology.Validate(combined));
        var hidden = configuration with { Options = new Dictionary<string, string> { [StorageSettingsFunctionsConstants.JCartEnabledOption] = bool.FalseString } };
        hidden = InputSettingsFunctions.Apply(hidden, InputSettingsFunctions.Describe(hidden));
        Assert.Equal(binding, Assert.Single(hidden.Input!.Controllers!, item => item.Port == 10));
        var visible = hidden with { Options = configuration.Options };
        var port = Assert.Single(InputSettingsFunctions.Describe(visible).ControllerPorts, item => item.Number == 11);
        Assert.Equal("host-a", port.PhysicalDeviceId);
        Assert.Equal("Keyboard:A", port.Bindings.Values["Y"]);
        Assert.Equal(3, port.DisplayNumber);
    }

    [Fact]
    public void HiddenMultitapBindingsKeepTheirIdentityAndProjectionIsCached()
    {
        var binding = new ControllerBinding(6, PeripheralCategory.SegaMegaDriveSixButton, "host-b",
            new Dictionary<string, string> { ["Y"] = "Keyboard:B" });
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers:
            [new(1, PeripheralCategory.SegaTeamPlayer), binding])));
        Assert.Equal(new[] { 6, 7, 8, 9 }, SegaInputTopology.Ports(configuration).Where(item => item.Parent == 1).Select(item => item.Index));
        Assert.Same(InputSnapshotFunctions.ProjectPlayers(configuration), InputSnapshotFunctions.ProjectPlayers(configuration));
        var hidden = configuration with { Input = configuration.Input! with { Controllers = [new(1, PeripheralCategory.None), binding] } };
        hidden = InputSettingsFunctions.Apply(hidden, InputSettingsFunctions.Describe(hidden));
        Assert.Equal(binding, Assert.Single(hidden.Input!.Controllers!, item => item.Port == 6));
    }

    [Theory]
    [InlineData(.01f, 3)]
    [InlineData(.1f, 26)]
    [InlineData(.5f, 128)]
    [InlineData(1f, 255)]
    public void RelativeMouseAxisRetainsItsAnalogProgression(float pressure, short expected)
    {
        var state = new EmulationInputAxisState();
        var controller = EmulationControllerState.Empty with { LeftX = (short)Math.Round(pressure * short.MaxValue) };
        Assert.InRange(EmulationSdk.InputProcessing.MapAxis("Controller:LeftStickRight", "Controller:LeftStickLeft",
            EmulationInputAxisMode.Relative, 255, 100, ref state,
            EmulationInputSnapshot.Empty with { Controllers = [controller] }, controller), (short)(expected - 1), expected);
    }

    [Fact]
    public void ExplicitMouseSourcesAreIndependentAndAnUnassignedMouseDoesNothing()
    {
        ControllerBinding Mouse(int port, string id) => new(port, PeripheralCategory.SegaMegaMouse, Mappings:
            new Dictionary<string, string>
            {
                ["MegaMouse.X.Positive"] = "Mouse:" + id + ":MoveRight", ["MegaMouse.X.Negative"] = "Mouse:" + id + ":MoveLeft",
                ["MegaMouse.Left"] = "Mouse:" + id + ":Left"
            });
        var configuration = CoreSettingsFunctions.Configure(new("MegaDrive", "segaemu", Input: new(Controllers: [Mouse(0, "mouse.a"), Mouse(1, "mouse.b")])));
        var projection = new SegaInputProjection();
        var input = EmulationInputSnapshot.Empty with
        {
            Pointer = new(1000, 1000, 0, true, true, true),
            Pointers = [new EmulationPointerState(2, 0, 0, true, false, false) { DeviceId = "mouse.a" },
                new EmulationPointerState(-3, 0, 0, false, false, false) { DeviceId = "mouse.b" }]
        };
        var mapped = projection.MapInput(input, configuration);
        Assert.Equal(4, mapped.Controllers[0].Pointer!.DeltaX);
        Assert.Equal(-6, mapped.Controllers[1].Pointer!.DeltaX);
        Assert.True(mapped.Controllers[0].Pointer!.Left);
        Assert.False(mapped.Controllers[1].Pointer!.Left);
        mapped = projection.MapInput(input with { Pointers = [new EmulationPointerState(900, 0, 0, true, false, false) { DeviceId = "unassigned" }] }, configuration);
        Assert.All(mapped.Controllers.Take(2), controller => Assert.Equal(0, controller.Pointer!.DeltaX));
        WithCore(configuration, (core, board) =>
        {
            Poll(core, projection.MapInput(input, configuration));
            Assert.Equal(4, board.Input.AnalogInputs[0]);
            Assert.Equal(-6, board.Input.AnalogInputs[8]);
            Assert.Equal(0x10, board.Input.DigitalInputs[0]);
            Assert.Equal(0, board.Input.DigitalInputs[4]);
        });
    }

    [Fact]
    public void AbsolutePointerConversionBelongsToEachSessionAndPort()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Dreamcast", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaDreamcastLightGun, Mappings: new Dictionary<string, string>
                { ["LeftStickRight"] = "Mouse:MoveRight", ["LeftStickLeft"] = "Mouse:MoveLeft" }),
             new(1, PeripheralCategory.SegaDreamcastLightGun)])));
        var first = new SegaInputProjection();
        var second = new SegaInputProjection();
        var moved = first.MapInput(EmulationInputSnapshot.Empty with { Pointer = new(2, 0, 0, false, false, false) }, configuration);
        Assert.Equal(512, moved.Controllers[0].LeftX);
        Assert.Equal(0, moved.Controllers[1].LeftX);
        Assert.Equal(512, first.MapInput(EmulationInputSnapshot.Empty, configuration).Controllers[0].LeftX);
        Assert.Equal(0, second.MapInput(EmulationInputSnapshot.Empty, configuration).Controllers[0].LeftX);
    }

    [Fact]
    public void SaturnMultitapKeepsEmptySocketsAndIndependentPackets()
    {
        var configuration = CoreSettingsFunctions.Configure(new("Saturn", "segaemu", Input: new(Controllers:
            [new(0, PeripheralCategory.SegaSaturnMultitap), new(1, PeripheralCategory.None),
             new(2, PeripheralCategory.SegaSaturnController), new(3, PeripheralCategory.None),
             new(4, PeripheralCategory.SegaSaturnThreeDControlPad), new(5, PeripheralCategory.None),
             new(6, PeripheralCategory.None), new(7, PeripheralCategory.None)])));
        var core = new ManagedCore();
        try
        {
            typeof(ManagedCore).GetField("_configuration", Private)!.SetValue(core, configuration);
            typeof(ManagedCore).GetMethod("InitializeSaturnControllers", Private)!.Invoke(core, null);
            var peripheral = (RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.SaturnPeripheral)typeof(ManagedCore).GetField("_saturnPeripheral", Private)!.GetValue(core)!;
            Assert.Equal(0x16, peripheral.Port1.Data[0]);
            Assert.Equal(0xff, peripheral.Port1.Data[4]);
            Assert.Equal(0x16, peripheral.Port1.Data[5]);
            Assert.Equal(15, peripheral.Port1.Size);
            Assert.Equal(0xf0, peripheral.Port2.Data[0]);
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, SegaInputTopology.Ports(configuration).Select(item => item.Index));
        }
        finally { core.Dispose(); }
    }
}
