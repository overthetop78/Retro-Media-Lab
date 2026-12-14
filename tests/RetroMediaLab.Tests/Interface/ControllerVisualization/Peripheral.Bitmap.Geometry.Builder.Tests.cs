using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Constants;
using System.Windows;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Interface.ControllerVisualization;

public sealed class PeripheralBitmapGeometryBuilderTests
{
    [Fact]
    public void UniqueBindingsCarryHardwareIdentityWhileAmbiguityRemainsUnresolved()
    {
        ControllerVisualZone[] zones = [new(EmulationControllerVisualControl.LeftTrigger, ControllerVisualZoneShape.Ellipse, 0, 0, 20, 20)];
        var commands = new Dictionary<EmulationControllerVisualControl, string> { [EmulationControllerVisualControl.LeftTrigger] = "pressure" };
        var unique = Assert.Single(PeripheralBitmapGeometryBuilder.Build(zones, commands, [new("left-trigger", "pressure")]));
        Assert.Equal("left-trigger", unique.ControlId);
        var ambiguous = Assert.Single(PeripheralBitmapGeometryBuilder.Build(zones, commands, [new("left-trigger", "pressure"), new("other", "pressure")]));
        Assert.Equal("LeftTrigger", ambiguous.ControlId);
        Assert.Null(ambiguous.PositionId);
    }

    [Fact]
    public void PhysicalSticksUseMobileOverlayWhileEmulatedZonesRemainSelectable()
    {
        RetroMediaLab.App.Contracts.Input.ControllerVisualZone[] zones =
        [
            new(EmulationControllerVisualControl.StickUp, ControllerVisualZoneShape.JoystickDirection, 0, 0, 20, 20),
            new(EmulationControllerVisualControl.LeftStick, ControllerVisualZoneShape.Ellipse, 5, 5, 5, 5)
        ];
        var bindings = new Dictionary<EmulationControllerVisualControl, RetroMediaLab.Emulation.Contracts.PeripheralControlBinding>
        {
            [EmulationControllerVisualControl.StickUp] = new("stick", "up") { PositionId = "up" },
            [EmulationControllerVisualControl.LeftStick] = new("click", "click")
        };
        Assert.True(Assert.Single(PeripheralBitmapGeometryBuilder.BuildPhysical(zones, bindings)).SuppressActiveHighlight);
        Assert.Equal(2, PeripheralBitmapGeometryBuilder.Build(zones, bindings.ToDictionary(pair => pair.Key, pair => pair.Value.CommandId), []).Count);
    }

    [Fact]
    public void PhysicalGeometryPreservesControlAndPositionInsteadOfVisualEnumNames()
    {
        var binding = new RetroMediaLab.Emulation.Contracts.PeripheralControlBinding("physical-pad", "host-up") { PositionId = "north" };
        var command = Assert.Single(PeripheralBitmapGeometryBuilder.BuildPhysical(
            [new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.DirectionalPad, 0, 0, 100, 100),
             new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 0, 0, 10, 10)],
            new Dictionary<EmulationControllerVisualControl, RetroMediaLab.Emulation.Contracts.PeripheralControlBinding>
            {
                [EmulationControllerVisualControl.DirectionUp] = binding
            }));
        Assert.Equal(binding.ControlId, command.ControlId);
        Assert.Equal(binding.PositionId, command.PositionId);
        Assert.Equal(binding.CommandId, command.CommandId);
        var geometry = Assert.Single(command.HitTestGeometries);
        Assert.Same(geometry, Assert.Single(command.HighlightGeometries));
        Assert.True(geometry.IsFrozen);
        Assert.True(geometry.FillContains(new Point(50, 20)));
        Assert.False(geometry.FillContains(new Point(50, 80)));
    }

    [Fact]
    public void EllipsePreservesPercentageBoundsAndSharesFrozenInteractionGeometry()
    {
        var result = PeripheralBitmapGeometryBuilder.Build(
            [new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 64, 54, 9, 13)],
            new Dictionary<EmulationControllerVisualControl, string> { [EmulationControllerVisualControl.FaceA] = "action" }, []);
        var command = Assert.Single(result);
        Assert.Equal("action", command.CommandId);
        var geometry = Assert.Single(command.HitTestGeometries);
        Assert.Equal(new Rect(64, 54, 9, 13), geometry.Bounds);
        Assert.True(geometry.IsFrozen);
        Assert.Same(geometry, Assert.Single(command.HighlightGeometries));
        Assert.True(geometry.FillContains(new Point(68.5, 60.5)));
        Assert.False(geometry.FillContains(new Point(64, 54)));
    }

    [Theory]
    [InlineData(EmulationControllerVisualControl.DirectionUp, 50, 20, 50, 80)]
    [InlineData(EmulationControllerVisualControl.StickUp, 50, 20, 50, 80)]
    [InlineData(EmulationControllerVisualControl.RightStickUp, 50, 20, 50, 80)]
    [InlineData(EmulationControllerVisualControl.CUp, 50, 20, 50, 80)]
    [InlineData(EmulationControllerVisualControl.DirectionDown, 50, 80, 50, 20)]
    [InlineData(EmulationControllerVisualControl.StickDown, 50, 80, 50, 20)]
    [InlineData(EmulationControllerVisualControl.RightStickDown, 50, 80, 50, 20)]
    [InlineData(EmulationControllerVisualControl.CDown, 50, 80, 50, 20)]
    [InlineData(EmulationControllerVisualControl.DirectionLeft, 20, 50, 80, 50)]
    [InlineData(EmulationControllerVisualControl.StickLeft, 20, 50, 80, 50)]
    [InlineData(EmulationControllerVisualControl.RightStickLeft, 20, 50, 80, 50)]
    [InlineData(EmulationControllerVisualControl.CLeft, 20, 50, 80, 50)]
    [InlineData(EmulationControllerVisualControl.DirectionRight, 80, 50, 20, 50)]
    [InlineData(EmulationControllerVisualControl.StickRight, 80, 50, 20, 50)]
    [InlineData(EmulationControllerVisualControl.RightStickRight, 80, 50, 20, 50)]
    [InlineData(EmulationControllerVisualControl.CRight, 80, 50, 20, 50)]
    public void DirectionsSelectOnlyTheirTriangle(EmulationControllerVisualControl control, double x, double y, double outsideX, double outsideY)
    {
        foreach (var shape in new[] { ControllerVisualZoneShape.DirectionalPad, ControllerVisualZoneShape.JoystickDirection })
        {
            var command = Assert.Single(PeripheralBitmapGeometryBuilder.Build(
                [new(control, shape, 0, 0, 100, 100)],
                new Dictionary<EmulationControllerVisualControl, string> { [control] = "direction" }, []));
            var geometry = Assert.Single(command.HitTestGeometries);
            Assert.True(geometry.FillContains(new Point(x, y)));
            Assert.False(geometry.FillContains(new Point(outsideX, outsideY)));
        }
    }

    [Fact]
    public void UnmappedAndEmptyZonesProduceNoCommands()
    {
        Assert.Empty(PeripheralBitmapGeometryBuilder.Build(
            [new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 0, 0, 10, 10),
             new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.DirectionalPad, 0, 0, 0, 10)],
            new Dictionary<EmulationControllerVisualControl, string> { [EmulationControllerVisualControl.DirectionUp] = "up" }, []));
    }
    [Theory]
    [InlineData(EmulationControllerVisualControl.StickUp)]
    [InlineData(EmulationControllerVisualControl.StickDown)]
    [InlineData(EmulationControllerVisualControl.StickLeft)]
    [InlineData(EmulationControllerVisualControl.StickRight)]
    [InlineData(EmulationControllerVisualControl.RightStickUp)]
    [InlineData(EmulationControllerVisualControl.RightStickDown)]
    [InlineData(EmulationControllerVisualControl.RightStickLeft)]
    [InlineData(EmulationControllerVisualControl.RightStickRight)]
    public void AnalogDirectionsRemainSelectableWithoutActiveHighlight(
        EmulationControllerVisualControl control)
    {
        var result = PeripheralBitmapGeometryBuilder.Build(
            [
                new(
                    control,
                    ControllerVisualZoneShape.JoystickDirection,
                    10d, 10d, 30d, 30d)
            ],

            new Dictionary<EmulationControllerVisualControl, string>
            {
                [control] = "analog-direction"
            },

            []);

        var command = Assert.Single(result);

        Assert.True(command.SuppressActiveHighlight);

        Assert.NotEmpty(command.HitTestGeometries);

        Assert.NotEmpty(command.HighlightGeometries);
    }

    [Fact]
    public void DigitalDirectionKeepsActiveHighlight()
    {
        var result = PeripheralBitmapGeometryBuilder.Build(
            [
                new(
                    EmulationControllerVisualControl.DirectionUp,
                    ControllerVisualZoneShape.DirectionalPad,
                    10d, 10d, 30d, 30d)
            ],

            new Dictionary<EmulationControllerVisualControl, string>
            {
                [EmulationControllerVisualControl.DirectionUp] = "up"
            },

            []);

        var command = Assert.Single(result);

        Assert.False(command.SuppressActiveHighlight);
    }
    [Fact]
    public void AnalogTriggerUsesHardwareControlIdentifier()
    {
        var result = PeripheralBitmapGeometryBuilder.Build(
            [
                new(
                    EmulationControllerVisualControl.LeftTrigger,
                    ControllerVisualZoneShape.RoundedRectangle,
                    10d, 10d, 20d, 5d)
            ],

            new Dictionary<EmulationControllerVisualControl, string>
            {
                [EmulationControllerVisualControl.LeftTrigger] =
                    EmulationControllerCommandIds.L2
            },

            [
                new(
                    PeripheralControlIds.LeftTrigger,
                    EmulationControllerCommandIds.L2)
            ]);

        var command = Assert.Single(result);

        Assert.Equal(
            PeripheralControlIds.LeftTrigger,
            command.ControlId);

        Assert.Equal(
            EmulationControllerCommandIds.L2,
            command.CommandId);
    }
}
