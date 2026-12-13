using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using Xunit;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

public sealed class PeripheralSvgCommandBindingTests
{
    [Fact]
    public void MaterialControlResolvesEmulatedCommand()
    {
        var definition = new PeripheralHardwareDefinition(
            "test-gamepad",
            "Test Gamepad",
            "Test",
            PeripheralHardwareCategory.Gamepad)
        {
            Controls =
            [
                new PeripheralControlDefinition(
                    "a",
                    new PeripheralName("A"),
                    PeripheralControlKind.Button)
                {
                    SvgZones =
                    [
                        new PeripheralSvgZone
                        {
                            ElementIds = ["button-a"]
                        }
                    ]
                }
            ]
        };

        var interactions =
            PeripheralSvgInteractionBuilder.Build(
                definition);

        var commands =
            PeripheralSvgCommandBuilder.Build(
                interactions,

                [
                    new PeripheralControlBinding(
                        "a",
                        "emulated-action")
                ]);

        var command = Assert.Single(commands);

        Assert.Equal(
            "emulated-action",
            command.CommandId);

        Assert.Equal(
            "a",
            command.Interaction.ControlId);

        Assert.Equal(
            "button-a",
            Assert.Single(
                command.Interaction.HitTestElementIds));
    }

    [Fact]
    public void DirectionalPositionsRemainIndependent()
    {
        var definition = new PeripheralHardwareDefinition(
            "test-gamepad",
            "Test Gamepad",
            "Test",
            PeripheralHardwareCategory.Gamepad)
        {
            Controls =
            [
                new PeripheralControlDefinition(
                    "dpad",
                    new PeripheralName("D-Pad"),
                    PeripheralControlKind.Switch)
                {
                    Positions =
                    [
                        new PeripheralControlPosition(
                            "up",
                            new PeripheralName("Up"))
                        {
                            SvgZones =
                            [
                                new PeripheralSvgZone
                                {
                                    ElementIds = ["dpad-up"]
                                }
                            ]
                        },

                        new PeripheralControlPosition(
                            "down",
                            new PeripheralName("Down"))
                        {
                            SvgZones =
                            [
                                new PeripheralSvgZone
                                {
                                    ElementIds = ["dpad-down"]
                                }
                            ]
                        }
                    ]
                }
            ]
        };

        var interactions =
            PeripheralSvgInteractionBuilder.Build(
                definition);

        var commands =
            PeripheralSvgCommandBuilder.Build(
                interactions,

                [
                    new PeripheralControlBinding(
                        "dpad",
                        "Up")
                    {
                        PositionId = "up"
                    },

                    new PeripheralControlBinding(
                        "dpad",
                        "Down")
                    {
                        PositionId = "down"
                    }
                ]);

        Assert.Equal(2, commands.Count);

        Assert.Equal(
            "dpad-up",

            Assert.Single(
                commands.Single(
                    item => item.CommandId == "Up")
                    .Interaction.HitTestElementIds));

        Assert.Equal(
            "dpad-down",

            Assert.Single(
                commands.Single(
                    item => item.CommandId == "Down")
                    .Interaction.HitTestElementIds));
    }
}
