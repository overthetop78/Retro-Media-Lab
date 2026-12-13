using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Services;
using Xunit;

namespace RetroMediaLab.Tests.Infrastructure.Hardware.Input;

public sealed class PeripheralPhysicalControlProjectionTests
{
    [Fact]
    public void IndependentControlsAreProjected()
    {
        PeripheralPhysicalControlMapping[] mappings =
        [
            new("a", "button:0"),
            new("b", "button:1")
        ];

        var sources =
            new Dictionary<string, float>
            {
                ["button:0"] = 1f,
                ["button:1"] = 0f
            };

        var result =
            new PeripheralControlValue[2];

        PeripheralPhysicalControlProjection.Project(
            mappings,
            sources,
            result);

        Assert.Equal("a", result[0].ControlId);

        Assert.Equal(1f, result[0].Value);

        Assert.Equal("b", result[1].ControlId);

        Assert.Equal(0f, result[1].Value);
    }

    [Fact]
    public void PositionsRemainIndependent()
    {
        PeripheralPhysicalControlMapping[] mappings =
        [
            new("directional-pad", "switch:0:up")
            {
                PositionId = "up"
            },

            new("directional-pad", "switch:0:right")
            {
                PositionId = "right"
            }
        ];

        var sources =
            new Dictionary<string, float>
            {
                ["switch:0:up"] = 1f,
                ["switch:0:right"] = 0f
            };

        var result =
            new PeripheralControlValue[2];

        PeripheralPhysicalControlProjection.Project(
            mappings,
            sources,
            result);

        Assert.Equal("up", result[0].PositionId);

        Assert.Equal(1f, result[0].Value);

        Assert.Equal("right", result[1].PositionId);

        Assert.Equal(0f, result[1].Value);
    }

    [Fact]
    public void AxisScaleAndOffsetAreApplied()
    {
        PeripheralPhysicalControlMapping[] mappings =
        [
            new("axis", "axis:0")
            {
                Scale = 2f,

                Offset = -1f
            }
        ];

        var sources =
            new Dictionary<string, float>
            {
                ["axis:0"] = 0.75f
            };

        var result =
            new PeripheralControlValue[1];

        PeripheralPhysicalControlProjection.Project(
            mappings,
            sources,
            result);

        Assert.Equal(
            0.5f,
            result[0].Value);
    }

    [Fact]
    public void MissingSourcesAreNeutral()
    {
        PeripheralPhysicalControlMapping[] mappings =
        [
            new("a", "button:0")
        ];

        var result =
            new PeripheralControlValue[1];

        PeripheralPhysicalControlProjection.Project(
            mappings,

            new Dictionary<string, float>(),

            result);

        Assert.Equal(
            0f,
            result[0].Value);
    }

    [Fact]
    public void InvalidNumericValuesAreNeutral()
    {
        PeripheralPhysicalControlMapping[] mappings =
        [
            new("axis", "axis:0")
        ];

        var sources =
            new Dictionary<string, float>
            {
                ["axis:0"] = float.NaN
            };

        var result =
            new PeripheralControlValue[1];

        PeripheralPhysicalControlProjection.Project(
            mappings,
            sources,
            result);

        Assert.Equal(
            0f,
            result[0].Value);
    }
}
