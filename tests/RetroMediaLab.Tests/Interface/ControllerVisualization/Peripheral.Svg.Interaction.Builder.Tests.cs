using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.Tests.Interface.ControllerVisualization;

public sealed class PeripheralSvgInteractionBuilderTests
{
    private static PeripheralHardwareDefinition Definition(params PeripheralControlDefinition[] controls)
        => new("synthetic", "Synthetic", "Unknown", PeripheralHardwareCategory.Gamepad) { Controls = controls };

    [Fact]
    public void RepeatedPositionIdsRemainScopedToTheirControls()
    {
        var definition = Definition(
            new("left", new("Left"), PeripheralControlKind.Switch)
            {
                SvgZones = [new() { ElementIds = ["left-base", "left-base"] }],
                Positions = [new("up", new("Up")) { SvgZones = [new()
                {
                    ElementIds = ["left-up"], HitTestElementIds = ["left-hit"],
                    HighlightElementIds = ["left-glow"], Animations = [new("left-motion", PeripheralSvgAnimationKind.TranslationX)]
                }] }]
            },
            new("right", new("Right"), PeripheralControlKind.Switch)
            {
                Positions = [new("up", new("Up")) { SvgZones = [new() { ElementIds = ["right-up"] }] }]
            });
        var result = PeripheralSvgInteractionBuilder.Build(definition);
        Assert.Equal(3, result.Count);
        Assert.Equal("left", result[0].ControlId);
        Assert.Null(result[0].PositionId);
        Assert.Equal(new[] { "left-base" }, result[0].ElementIds);
        Assert.Equal(result[0].ElementIds, result[0].HitTestElementIds);
        Assert.Equal(result[0].ElementIds, result[0].HighlightElementIds);
        Assert.Equal("left", result[1].ControlId);
        Assert.Equal("up", result[1].PositionId);
        Assert.Equal(new[] { "left-hit" }, result[1].HitTestElementIds);
        Assert.Equal(new[] { "left-glow" }, result[1].HighlightElementIds);
        Assert.Equal(new[] { "left-motion" }, result[1].Animations.Select(animation => animation.ElementId));
        Assert.Equal("right", result[2].ControlId);
        Assert.Equal("up", result[2].PositionId);
        Assert.Equal(new[] { "right-up" }, result[2].HitTestElementIds);
    }

    [Fact]
    public void MultipleZonesMergeWithoutChangingSvgIdentifierCase()
    {
        var definition = Definition(new PeripheralControlDefinition("axis", new("Axis"), PeripheralControlKind.Axis)
        {
            SvgZones =
            [
                new() { ElementIds = ["Face", "button"], HitTestElementIds = ["hit"], Animations = [new("A", PeripheralSvgAnimationKind.TranslationX), new("A", PeripheralSvgAnimationKind.TranslationX)] },
                new() { ElementIds = ["Face", "Button"], HitTestElementIds = ["hit"], Animations = [new("B", PeripheralSvgAnimationKind.TranslationX)] }
            ]
        });
        var interaction = Assert.Single(PeripheralSvgInteractionBuilder.Build(definition));
        Assert.Equal(new[] { "Face", "button", "Button" }, interaction.ElementIds);
        Assert.Equal(new[] { "hit" }, interaction.HitTestElementIds);
        Assert.Equal(interaction.ElementIds, interaction.HighlightElementIds);
        Assert.Equal(new[] { "A", "B" }, interaction.Animations.Select(animation => animation.ElementId));
    }

    [Fact]
    public void UnmappedControlsAndPositionsDoNotInventInteractions()
    {
        var definition = Definition(new PeripheralControlDefinition("button", new("Button"), PeripheralControlKind.Button)
        {
            Positions = [new("pressed", new("Pressed"))]
        });
        Assert.Empty(PeripheralSvgInteractionBuilder.Build(definition));
    }
}
