using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

public sealed class PeripheralSvgStateComparisonTests
{
    [Fact]
    public void EmptyStatesAreEqual()
    {
        Assert.True(
            PeripheralSvgStateComparison.AreEqual(
                new PeripheralSvgState(),
                new PeripheralSvgState()));
    }

    [Fact]
    public void IdenticalCommandsAreEqual()
    {
        var left = new PeripheralSvgState
        {
            CommandValues =
                new Dictionary<string, float>
                {
                    ["a"] = 1f,
                    ["b"] = 0f
                }
        };

        var right = new PeripheralSvgState
        {
            CommandValues =
                new Dictionary<string, float>
                {
                    ["b"] = 0f,
                    ["a"] = 1f
                }
        };

        Assert.True(
            PeripheralSvgStateComparison.AreEqual(
                left,
                right));
    }

    [Fact]
    public void DifferentValuesAreDetected()
    {
        var left = new PeripheralSvgState
        {
            CommandValues =
                new Dictionary<string, float>
                {
                    ["axis"] = 0.25f
                }
        };

        var right = new PeripheralSvgState
        {
            CommandValues =
                new Dictionary<string, float>
                {
                    ["axis"] = 0.75f
                }
        };

        Assert.False(
            PeripheralSvgStateComparison.AreEqual(
                left,
                right));
    }

    [Fact]
    public void PhysicalPositionsRemainDistinct()
    {
        var left = new PeripheralSvgState
        {
            PhysicalValues =
            [
                new("dpad", "up", 1f)
            ]
        };

        var right = new PeripheralSvgState
        {
            PhysicalValues =
            [
                new("dpad", "down", 1f)
            ]
        };

        Assert.False(
            PeripheralSvgStateComparison.AreEqual(
                left,
                right));
    }

    [Fact]
    public void IdenticalPhysicalValuesAreEqual()
    {
        var left = new PeripheralSvgState
        {
            PhysicalValues =
            [
                new("dpad", "up", 1f),
                new("axis", null, 0.5f)
            ]
        };

        var right = new PeripheralSvgState
        {
            PhysicalValues =
            [
                new("dpad", "up", 1f),
                new("axis", null, 0.5f)
            ]
        };

        Assert.True(
            PeripheralSvgStateComparison.AreEqual(
                left,
                right));
    }
}
