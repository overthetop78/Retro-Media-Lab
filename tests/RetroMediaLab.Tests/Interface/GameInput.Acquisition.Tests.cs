using RetroMediaLab.App.Services.Input.Emulation.Windows;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.SDL;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows;

namespace RetroMediaLab.Tests.Interface;

[Collection("WPF")]
public sealed class GameInputAcquisitionTests(StaExecutionScenarios sta)
{
    [Fact]
    public void RawMappingPreservesSdlValuesAndOriginalQuantization()
    {
        var database = new SdlControllerDatabaseEntry("synthetic", new Dictionary<string, string>
        {
            ["a"] = "b0", ["b"] = "b1", ["leftx"] = "a0", ["lefty"] = "a1",
            ["rightx"] = "a2", ["righty"] = "a3", ["lefttrigger"] = "a3",
            ["righttrigger"] = "b0", ["dpup"] = "h0.1", ["dpright"] = "h0.2"
        });
        var physical = new RawGameControllerState("raw", [true, false],
            [GameInputSwitchPosition.UpRight], [0, .5, 1, .75], 7, database, true);
        var state = RawGameControllerEmulationMapper.Map(physical);
        Assert.Equal("raw", state.DeviceId);
        Assert.Equal(0u, state.Buttons);
        Assert.Equal(-32767, state.LeftX);
        Assert.Equal(0, state.LeftY);
        Assert.Equal(32767, state.RightX);
        Assert.Equal(16384, state.RightY);
        Assert.Equal(191, state.LeftTrigger);
        Assert.Equal(255, state.RightTrigger);
        Assert.Equal(1f, state.Controls["ButtonA"]);
        Assert.Equal(0f, state.Controls["ButtonB"]);
        Assert.Equal(1f, state.Controls["Button1"]);
        Assert.Equal(.75f, state.Controls["Axis3"]);
        Assert.Equal(1f, state.Controls["Switch1Up"]);
        Assert.Equal(1f, state.Controls["Switch1Right"]);
        Assert.Equal(1f, state.Controls["DPadUp"]);
        Assert.Equal(0f, state.Controls["DPadDown"]);
        var unavailable = RawGameControllerEmulationMapper.Map(physical with { IsAvailable = false });
        Assert.Equal("raw", unavailable.DeviceId);
        Assert.Empty(unavailable.Controls);
    }

    [Fact]
    public Task PhysicalSnapshotPreservesKeyboardMouseAggregationAndDeviceIds() => sta.Run(() =>
    {
        var controller = new EmulationControllerState(1, 2, 3, 4, 5, 6, 7) { DeviceId = "controller" };
        var snapshot = new WindowsPhysicalInputState(
            [new GameInputKeyState { VirtualKey = 65 }, new GameInputKeyState { VirtualKey = 65 }],
            [new GameInputMouseReading("first", (long)int.MaxValue + 4, -5, 2, 120, GameInputMouseButtons.Left),
             new GameInputMouseReading("second", -4, 9, -1, 240, GameInputMouseButtons.Right)],
            [], []);
        var state = WindowsEmulationInputMapper.Map(snapshot, new[] { controller });
        Assert.Contains(EmulationKey.A, state.Keys);
        Assert.Single(state.Keys);
        Assert.Equal(int.MaxValue, state.Pointer.DeltaX);
        Assert.Equal(4, state.Pointer.DeltaY);
        Assert.Equal(360, state.Pointer.Wheel);
        Assert.Equal(1, state.Pointer.HorizontalWheel);
        Assert.True(state.Pointer.Left);
        Assert.True(state.Pointer.Right);
        Assert.Equal("first", state.Pointers[0].DeviceId);
        Assert.Equal("second", state.Pointers[1].DeviceId);
        Assert.Equal(int.MaxValue, state.Pointers[0].DeltaX);
        Assert.Same(controller, Assert.Single(state.Controllers));
    });

    [Fact]
    public void WindowsAcquisitionAndSdkFollowDependencyDirection()
    {
        var assembly = typeof(GameInputDeviceMonitor).Assembly;
        Assert.Same(assembly, typeof(RawGameControllerFallback).Assembly);
        Assert.Contains(assembly.GetReferencedAssemblies(), reference => reference.Name == "retromedialab.emulation");
        Assert.DoesNotContain(typeof(EmulationControllerState).Assembly.GetReferencedAssemblies(), reference => reference.Name == "retromedialab.infrastructure");
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference =>
            reference.Name is "retromedialab.app" or "PresentationFramework" or "PresentationCore");
    }
}