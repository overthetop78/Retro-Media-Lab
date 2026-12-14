using System.Reflection;
using System.Windows;
using System.Windows.Media;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Tests.Application.TestInfrastructure;

namespace RetroMediaLab.Tests.Interface.ControllerVisualization;

[Collection("WPF")]
public sealed class PeripheralBitmapAnalogTests(StaExecutionScenarios sta)
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

    [Fact]
    public Task InteractionReadsCombinedTriggerPressureBeforeDrawing() => sta.Run(() =>
    {
        var view = new ControllerVisualizer { PeripheralId = PeripheralHardwareIds.NintendoGameCubePad,
            Mode = PeripheralVisualizationMode.Emulated,
            ControlBindings = [new(PeripheralControlIds.LeftTrigger, "full"), new(PeripheralControlIds.LeftTrigger, "half") { Scale = .5f }],
            SvgState = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["full"] = 0, ["half"] = 1 } } };
        var type = typeof(ControllerVisualizer);
        type.GetField("_bitmapProfile", Private)!.SetValue(view,
            new RetroMediaLab.App.Contracts.Input.ControllerArtworkProfile("synthetic", new DrawingImage(), []));
        try
        {
            var command = new PeripheralSvgCommandGeometry("full", PeripheralControlIds.LeftTrigger, null, [], [], []);
            var method = type.GetMethod("ReadArtworkInteractionValue", Private)!;
            Assert.Equal(.5f, (float)method.Invoke(view, [command])!);
            view.Mode = PeripheralVisualizationMode.Physical;
            view.SvgState = new PeripheralSvgState { PhysicalValues = [new(PeripheralControlIds.LeftTrigger, null, .35f)] };
            Assert.Equal(.35f, (float)method.Invoke(view, [command])!);
        }
        finally { type.GetMethod("ReleaseArtwork", Private)!.Invoke(view, null); }
    });

    [Fact]
    public Task SuppressedDirectionStillSupportsHoverAndHitTesting() => sta.Run(() =>
    {
        var view = new ControllerVisualizer { Mode = PeripheralVisualizationMode.Emulated,
            SvgState = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["up"] = 1 } } };
        var type = typeof(ControllerVisualizer);
        var geometry = new RectangleGeometry(new Rect(0, 0, 20, 20));
        var command = new PeripheralSvgCommandGeometry("up", "stick-y", "up", [geometry], [geometry], []) { SuppressActiveHighlight = true };
        type.GetField("_bitmapProfile", Private)!.SetValue(view, new RetroMediaLab.App.Contracts.Input.ControllerArtworkProfile("synthetic",
            new DrawingImage(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 100, 100)))), []));
        try
        {
            type.GetField("_commandGeometries", Private)!.SetValue(view, new[] { command });
            view.Measure(new Size(100, 100));
            view.Arrange(new Rect(0, 0, 100, 100));
            int DrawCount()
            {
                var group = new DrawingGroup();
                using (var context = group.Open()) type.GetMethod("DrawArtworkInteractions", Private)!.Invoke(view, [context]);
                int Count(Drawing drawing) => drawing is DrawingGroup nested ? nested.Children.Sum(Count) : drawing is GeometryDrawing ? 1 : 0;
                return Count(group);
            }
            Assert.Equal(0, DrawCount());
            var hit = Assert.IsType<PeripheralSvgTarget>(type.GetMethod("HitTestArtworkCommand", Private)!.Invoke(view, [new Point(10, 10)]));
            Assert.Equal("up", hit.CommandId);
            type.GetField("_hoveredTarget", Private)!.SetValue(view, hit);
            Assert.Equal(1, DrawCount());
            type.GetField("_hoveredTarget", Private)!.SetValue(view, null);
            type.GetField("_commandGeometries", Private)!.SetValue(view, new[] { command with { SuppressActiveHighlight = false } });
            Assert.Equal(1, DrawCount());
        }
        finally { type.GetMethod("ReleaseArtwork", Private)!.Invoke(view, null); }
    });

    [Theory]
    [InlineData(false, .25f, .5f, false, 42, 36)]
    [InlineData(true, .25f, .5f, false, 42, 36)]
    [InlineData(false, -1f, -1f, true, 32, 48)]
    [InlineData(true, 2f, -2f, true, 48, 48)]
    public Task StickUsesSignedAxesInBothModes(bool emulated, float x, float y, bool click, double expectedX, double expectedY) => sta.Run(() =>
    {
        var view = new ControllerVisualizer
        {
            Mode = emulated ? PeripheralVisualizationMode.Emulated : PeripheralVisualizationMode.Physical,
            ControlBindings = [new("x", "axis-x"), new("y", "axis-y"), new("click", "stick-click")],
            SvgState = emulated
                ? new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["axis-x"] = x, ["axis-y"] = y, ["stick-click"] = click ? 1 : 0 } }
                : new PeripheralSvgState { PhysicalValues = [new("x", null, x), new("y", null, y), new("click", null, click ? 1 : 0)] }
        };
        typeof(ControllerVisualizer).GetField("_peripheralDefinition", Private)!.SetValue(view,
            new PeripheralHardwareDefinition("synthetic", "Synthetic", "Synthetic", PeripheralHardwareCategory.Gamepad)
            {
                Controls = [new("x", new("X"), PeripheralControlKind.Axis), new("y", new("Y"), PeripheralControlKind.Axis), new("click", new("Click"), PeripheralControlKind.Button)]
            });
        var group = DrawStick(view, new("x", "y", "click", new Rect(10, 20, 20, 40)));
        var geometry = Assert.IsType<EllipseGeometry>(Assert.IsType<GeometryDrawing>(Assert.Single(group.Children)).Geometry);
        Assert.Equal(new Point(expectedX, expectedY), geometry.Center);
        Assert.Equal(12, geometry.RadiusX);
        Assert.Equal(12, geometry.RadiusY);
    });

    [Fact]
    public Task DirectionalPositionsDoNotMoveTheStickAndClickIsOptional() => sta.Run(() =>
    {
        var view = new ControllerVisualizer
        {
            Mode = PeripheralVisualizationMode.Physical,
            SvgState = new PeripheralSvgState { PhysicalValues = [new("x", "right", 1), new("y", "up", 1), new("click", null, 1)] }
        };
        Assert.Empty(DrawStick(view, new("x", "y", null, new Rect(10, 20, 20, 40))).Children);
        view.SvgState = new PeripheralSvgState { PhysicalValues = [new("x", null, float.NaN), new("y", null, float.PositiveInfinity)] };
        Assert.Empty(DrawStick(view, new("x", "y", null, new Rect(10, 20, 20, 40))).Children);
    });

    [Fact]
    public Task ClickChangesColorIndependentlyAndReleaseRemovesOverlay() => sta.Run(() =>
    {
        var view = new ControllerVisualizer { Mode = PeripheralVisualizationMode.Physical };
        var stick = new PeripheralBitmapAnalogStick("x", "y", "click", new Rect(10, 20, 20, 40));
        view.SvgState = new PeripheralSvgState { PhysicalValues = [new("x", null, .5f)] };
        var moved = Assert.IsType<GeometryDrawing>(Assert.Single(DrawStick(view, stick).Children));
        view.SvgState = new PeripheralSvgState { PhysicalValues = [new("x", null, .5f), new("click", null, 1)] };
        var pressed = Assert.IsType<GeometryDrawing>(Assert.Single(DrawStick(view, stick).Children));
        Assert.Equal(moved.Geometry.Bounds, pressed.Geometry.Bounds);
        Assert.NotEqual(((SolidColorBrush)moved.Brush).Color, ((SolidColorBrush)pressed.Brush).Color);
        view.SvgState = PeripheralSvgState.Empty;
        Assert.Empty(DrawStick(view, stick).Children);
    });

    [Theory]
    [InlineData(.005f, .2)]
    [InlineData(.25f, 10)]
    [InlineData(.5f, 20)]
    [InlineData(2f, 40)]
    public Task TriggerFillIsProgressiveAndClipped(float value, double height) => sta.Run(() =>
    {
        var geometry = new RectangleGeometry(new Rect(10, 20, 20, 40), 2, 2);
        var group = new DrawingGroup();
        using (var context = group.Open())
            typeof(ControllerVisualizer).GetMethod("DrawAnalogTrigger", Private)!.Invoke(null, [context, geometry, value, new Pen(Brushes.Blue, 1)]);
        var clipped = Assert.IsType<DrawingGroup>(group.Children[0]);
        Assert.Same(geometry, clipped.ClipGeometry);
        var fill = Assert.IsType<GeometryDrawing>(Assert.Single(clipped.Children));
        Assert.Equal(10, fill.Geometry.Bounds.X);
        Assert.Equal(20, fill.Geometry.Bounds.Width);
        Assert.Equal(60 - height, fill.Geometry.Bounds.Y, 6);
        Assert.Equal(height, fill.Geometry.Bounds.Height, 6);
    });

    [Theory]
    [InlineData(.005f, true)]
    [InlineData(0f, false)]
    [InlineData(-.005f, false)]
    [InlineData(float.NaN, false)]
    public Task TriggerInteractionDoesNotAddASecondDeadZone(float value, bool active) => sta.Run(() =>
    {
        var view = new ControllerVisualizer
        {
            Mode = PeripheralVisualizationMode.Physical,
            SvgState = new PeripheralSvgState { PhysicalValues = [new("trigger", null, value)] }
        };
        var type = typeof(ControllerVisualizer);
        var geometry = new RectangleGeometry(new Rect(0, 0, 20, 40));
        type.GetField("_peripheralDefinition", Private)!.SetValue(view,
            new PeripheralHardwareDefinition("test", "Test", "Test", PeripheralHardwareCategory.Gamepad)
            { Controls = [new("trigger", new("Trigger"), PeripheralControlKind.Axis) { AxisRange = PeripheralAxisRange.Unipolar }] });
        type.GetField("_bitmapProfile", Private)!.SetValue(view,
            new RetroMediaLab.App.Contracts.Input.ControllerArtworkProfile("test", new DrawingImage(), []));
        try
        {
            type.GetField("_commandGeometries", Private)!.SetValue(view,
                new[] { new PeripheralSvgCommandGeometry("command", "trigger", null, [geometry], [geometry], []) });
            var group = new DrawingGroup();
            using (var context = group.Open())
                type.GetMethod("DrawArtworkInteractions", Private)!.Invoke(view, [context]);
            bool HasGeometry(Drawing drawing) => drawing is GeometryDrawing
                || drawing is DrawingGroup nested && nested.Children.Any(HasGeometry);
            Assert.Equal(active, HasGeometry(group));
        }
        finally { type.GetMethod("ReleaseArtwork", Private)!.Invoke(view, null); }
    });

    [Fact]
    public Task TriggerCapabilityUsesHardwareAndEmulatedBindings() => sta.Run(() =>
    {
        var view = new ControllerVisualizer
        {
            PeripheralId = PeripheralHardwareIds.XboxSeries,
            Mode = PeripheralVisualizationMode.Emulated,
            ControlBindings = [new(PeripheralControlIds.LeftTrigger, "trigger-command")]
        };
        var command = Assert.Single(PeripheralBitmapGeometryBuilder.Build(
            [new(EmulationControllerVisualControl.LeftTrigger, RetroMediaLab.App.Enums.Input.ControllerVisualZoneShape.Ellipse, 0, 0, 20, 20)],
            new Dictionary<EmulationControllerVisualControl, string> { [EmulationControllerVisualControl.LeftTrigger] = "trigger-command" },
            view.ControlBindings));
        Assert.Equal(PeripheralControlIds.LeftTrigger, command.ControlId);
        Assert.True((bool)typeof(ControllerVisualizer).GetMethod("IsBitmapAnalogTrigger", Private)!.Invoke(view, [command.ControlId])!);
        typeof(ControllerVisualizer).GetField("_peripheralDefinition", Private)!.SetValue(view,
            new PeripheralHardwareDefinition("digital", "Digital", "Synthetic", PeripheralHardwareCategory.Gamepad)
            { Controls = [new(PeripheralControlIds.LeftTrigger, new("L"), PeripheralControlKind.Button)] });
        Assert.False((bool)typeof(ControllerVisualizer).GetMethod("IsBitmapAnalogTrigger", Private)!.Invoke(view, [command.ControlId])!);
    });

    [Fact]
    public void AnalogBuilderDeduplicatesSticksAndIgnoresInvalidZones()
    {
        var sticks = PeripheralBitmapAnalogBuilder.Build(
        [
            new(EmulationControllerVisualControl.StickUp, RetroMediaLab.App.Enums.Input.ControllerVisualZoneShape.JoystickDirection, 1, 2, 10, 20),
            new(EmulationControllerVisualControl.StickUp, RetroMediaLab.App.Enums.Input.ControllerVisualZoneShape.JoystickDirection, 1, 2, 10, 20),
            new(EmulationControllerVisualControl.RightStickUp, RetroMediaLab.App.Enums.Input.ControllerVisualZoneShape.JoystickDirection, 1, 2, 0, 20)
        ], RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals.PeripheralHardwareCatalog.Get(PeripheralHardwareIds.XboxSeries));
        Assert.Equal(PeripheralControlIds.LeftStickX, Assert.Single(sticks).AxisXControlId);
    }

    private static DrawingGroup DrawStick(ControllerVisualizer view, PeripheralBitmapAnalogStick stick)
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
            typeof(ControllerVisualizer).GetMethod("DrawBitmapAnalogStick", Private)!.Invoke(view, [context, new Rect(0, 0, 200, 100), stick]);
        return group;
    }

    [Fact]
    public Task ResizeScalesMovementAndRadiusWithoutChangingInput() => sta.Run(() =>
    {
        var view = new ControllerVisualizer { Mode = PeripheralVisualizationMode.Physical,
            SvgState = new PeripheralSvgState { PhysicalValues = [new("x", null, .25f), new("y", null, .5f)] } };
        var stick = new PeripheralBitmapAnalogStick("x", "y", null, new Rect(10, 20, 20, 40));
        var group = new DrawingGroup();
        using (var context = group.Open())
            typeof(ControllerVisualizer).GetMethod("DrawBitmapAnalogStick", Private)!.Invoke(view, [context, new Rect(0, 0, 400, 200), stick]);
        var ellipse = Assert.IsType<EllipseGeometry>(Assert.IsType<GeometryDrawing>(Assert.Single(group.Children)).Geometry);
        Assert.Equal(new Point(84, 72), ellipse.Center);
        Assert.Equal(24, ellipse.RadiusX);
    });
}
