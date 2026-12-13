using System.Windows;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Interface.ControllerVisualization;

public sealed class PeripheralBitmapGeometryBuilderTests
{
    [Fact]
    public void EllipsePreservesPercentageBoundsAndSharesFrozenInteractionGeometry()
    {
        var result = PeripheralBitmapGeometryBuilder.Build(
            [new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 64, 54, 9, 13)],
            new Dictionary<EmulationControllerVisualControl, string> { [EmulationControllerVisualControl.FaceA] = "action" });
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
    [InlineData(EmulationControllerVisualControl.DirectionDown, 50, 80, 50, 20)]
    [InlineData(EmulationControllerVisualControl.DirectionLeft, 20, 50, 80, 50)]
    [InlineData(EmulationControllerVisualControl.DirectionRight, 80, 50, 20, 50)]
    public void DirectionsSelectOnlyTheirTriangle(EmulationControllerVisualControl control, double x, double y, double outsideX, double outsideY)
    {
        var command = Assert.Single(PeripheralBitmapGeometryBuilder.Build(
            [new(control, ControllerVisualZoneShape.DirectionalPad, 0, 0, 100, 100)],
            new Dictionary<EmulationControllerVisualControl, string> { [control] = "direction" }));
        var geometry = Assert.Single(command.HitTestGeometries);
        Assert.True(geometry.FillContains(new Point(x, y)));
        Assert.False(geometry.FillContains(new Point(outsideX, outsideY)));
    }

    [Fact]
    public void UnmappedAndEmptyZonesProduceNoCommands()
    {
        Assert.Empty(PeripheralBitmapGeometryBuilder.Build(
            [new(EmulationControllerVisualControl.FaceA, ControllerVisualZoneShape.Ellipse, 0, 0, 10, 10),
             new(EmulationControllerVisualControl.DirectionUp, ControllerVisualZoneShape.DirectionalPad, 0, 0, 0, 10)],
            new Dictionary<EmulationControllerVisualControl, string> { [EmulationControllerVisualControl.DirectionUp] = "up" }));
    }
}
