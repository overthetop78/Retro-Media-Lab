using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

namespace RetroMediaLab.Tests.Interface.ControllerVisualization;

public sealed class PeripheralAnalogValueResolverTests
{
    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(1f, 0f, -1f)]
    [InlineData(0f, 1f, 1f)]
    [InlineData(.35f, 0f, -.35f)]
    [InlineData(1f, 1f, 0f)]
    [InlineData(2f, .5f, -.5f)]
    [InlineData(float.NaN, 1f, 1f)]
    public void OpposingCommandsUseHardwareDirections(float negative, float positive, float expected)
    {
        var axis = Assert.Single(PeripheralHardwareCatalog.Get(PeripheralHardwareIds.Dreamcast).Controls, control => control.Id == PeripheralControlIds.LeftStickX);
        PeripheralControlBinding[] bindings =
        [
            new(axis.Id, "minus") { PositionId = PeripheralControlIds.Left },
            new(axis.Id, "plus") { PositionId = PeripheralControlIds.Right }
        ];
        var state = new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["minus"] = negative, ["plus"] = positive } };
        Assert.Equal(expected, PeripheralAnalogValueResolver.ReadEmulated(axis, bindings, state));
    }

    [Fact]
    public void MissingBindingsAreNeutralAndTriggersKeepTheirPressure()
    {
        var definition = PeripheralHardwareCatalog.Get(PeripheralHardwareIds.Dreamcast);
        var axis = Assert.Single(definition.Controls, control => control.Id == PeripheralControlIds.LeftStickY);
        Assert.Equal(0, PeripheralAnalogValueResolver.ReadEmulated(axis, [], PeripheralSvgState.Empty));
        var trigger = Assert.Single(definition.Controls, control => control.Id == PeripheralControlIds.LeftTrigger);
        Assert.Equal(.35f, PeripheralAnalogValueResolver.ReadEmulated(trigger, [new(trigger.Id, "pressure")],
            new PeripheralSvgState { CommandValues = new Dictionary<string, float> { ["pressure"] = .35f } }));
    }
    private static readonly PeripheralControlDefinition Trigger =
            new(
                "trigger",
                new PeripheralName("Trigger"),
                PeripheralControlKind.Axis)
            {
                AxisRange = PeripheralAxisRange.Unipolar,
                Minimum = 0d,
                Maximum = 1d,
                Neutral = 0d
            };

        private static readonly PeripheralControlBinding[] Bindings =
        [
            new("trigger", "full"),

            new("trigger", "half")
            {
                Scale = 0.5f
            }
        ];

        [Theory]
        [InlineData(0f, 0f, 0f)]
        [InlineData(0f, 1f, 0.5f)]
        [InlineData(0.25f, 0f, 0.25f)]
        [InlineData(0.25f, 1f, 0.5f)]
        [InlineData(0.75f, 1f, 0.75f)]
        [InlineData(1f, 1f, 1f)]
        public void TriggerUsesMaximumScaledPressure(
            float full,
            float half,
            float expected)
        {
            var state = new PeripheralSvgState
            {
                CommandValues =
                    new Dictionary<string, float>
                    {
                        ["full"] = full,
                        ["half"] = half
                    }
            };

            float actual =
                PeripheralAnalogValueResolver.ReadEmulated(
                    Trigger,
                    Bindings,
                    state);

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void InvalidPressureDoesNotActivateTrigger()
        {
            var state = new PeripheralSvgState
            {
                CommandValues =
                    new Dictionary<string, float>
                    {
                        ["full"] = float.NaN,
                        ["half"] = float.PositiveInfinity
                    }
            };

            Assert.Equal(
                0f,
                PeripheralAnalogValueResolver.ReadEmulated(
                    Trigger,
                    Bindings,
                    state));
        }
    private static readonly PeripheralControlDefinition Axis =
        new(
            "stick-x",
            new PeripheralName("Stick X"),
            PeripheralControlKind.Axis)
        {
            AxisRange = PeripheralAxisRange.Bipolar,
            Minimum = -1d,
            Maximum = 1d,
            Neutral = 0d,
            NegativeDirectionId = "left",
            PositiveDirectionId = "right"
        };

    private static readonly PeripheralControlBinding[] AxisBindings =
    [
        new("stick-x", "negative")
        {
            PositionId = "left"
        },

        new("stick-x", "positive")
        {
            PositionId = "right"
        }
    ];

    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(1f, 0f, -1f)]
    [InlineData(0f, 1f, 1f)]
    [InlineData(0.25f, 0f, -0.25f)]
    [InlineData(0f, 0.75f, 0.75f)]
    [InlineData(1f, 1f, 0f)]
    [InlineData(0.75f, 0.25f, -0.5f)]
    [InlineData(0.25f, 0.75f, 0.5f)]
    [InlineData(2f, 0f, -1f)]
    [InlineData(0f, 2f, 1f)]
    public void BipolarAxisPreservesSignedPressure(
        float negative,
        float positive,
        float expected)
    {
        var state = new PeripheralSvgState
        {
            CommandValues =
                new Dictionary<string, float>
                {
                    ["negative"] = negative,
                    ["positive"] = positive
                }
        };

        Assert.Equal(
            expected,
            PeripheralAnalogValueResolver.ReadEmulated(
                Axis,
                AxisBindings,
                state));
    }

    [Fact]
    public void UnassignedAxisRemainsNeutral()
    {
        Assert.Equal(
            0f,
            PeripheralAnalogValueResolver.ReadEmulated(
                Axis,
                [],
                PeripheralSvgState.Empty));
    }

    [Fact]
    public void InvalidAxisValuesRemainNeutral()
    {
        var state = new PeripheralSvgState
        {
            CommandValues =
                new Dictionary<string, float>
                {
                    ["negative"] = float.NaN,
                    ["positive"] = float.PositiveInfinity
                }
        };

        Assert.Equal(
            0f,
            PeripheralAnalogValueResolver.ReadEmulated(
                Axis,
                AxisBindings,
                state));
    }
}
