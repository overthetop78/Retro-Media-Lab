using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralAxisTests
{
    [Theory]
    [InlineData("Axis0", "Axis0Negative", "Axis0Positive")]
    [InlineData("Axis17", "Axis17Negative", "Axis17Positive")]
    [InlineData("Axis203", "Axis203Negative", "Axis203Positive")]
    public void FullAxesResolveToExistingDirectionalSources(string control, string negative, string positive)
    {
        var source = EmulationSdk.PeripheralProcessing.ResolveAxisSource("Controller:pad:" + control);
        Assert.NotNull(source);
        Assert.Equal("pad", source.Value.DeviceId);
        Assert.Equal(negative.Length == 0 ? "" : "Controller:pad:" + negative, source.Value.NegativeSource);
        Assert.Equal("Controller:pad:" + positive, source.Value.PositiveSource);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mouse:X")]
    [InlineData("Controller:LeftStickX")]
    [InlineData("Controller:pad:Axis-1")]
    [InlineData("Controller:pad:AxisBad")]
    [InlineData("Controller:pad:")]
    [InlineData("Controller:pad:ButtonA")]
    [InlineData("Controller:pad:LeftStickX")]
    [InlineData("Controller:pad:LeftStickY")]
    [InlineData("Controller:pad:RightStickX")]
    [InlineData("Controller:pad:RightStickY")]
    [InlineData("Controller:pad:LeftTrigger")]
    [InlineData("Controller:pad:RightTrigger")]
    public void InvalidOrNonAxisSourcesAreNotResolved(string? expression)
        => Assert.Null(EmulationSdk.PeripheralProcessing.ResolveAxisSource(expression));

    [Theory]
    [InlineData(false, false, false, .35f)]
    [InlineData(true, false, false, -1f)]
    [InlineData(false, true, false, 1f)]
    [InlineData(true, true, false, 0f)]
    [InlineData(false, false, true, -.35f)]
    [InlineData(true, false, true, 1f)]
    public void DigitalDirectionsOverrideAnalogBeforeFinalInversion(bool negative, bool positive, bool inverted, float expected)
    {
        var source = EmulationSdk.PeripheralProcessing.ResolveAxisSource("Controller:pad:Axis0");
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Controllers = [EmulationControllerState.Empty with
            {
                DeviceId = "pad",
                Controls = new(new Dictionary<string, float> { ["Axis0"] = .675f })
            }]
        };
        Assert.Equal(expected, EmulationSdk.PeripheralProcessing.ResolveAnalogValue(source, negative, positive, inverted, snapshot), 5);
        Assert.Equal(0f, EmulationSdk.PeripheralProcessing.ReadAxis(source,
            snapshot with { Controllers = [snapshot.Controllers[0] with { DeviceId = "other" }] }));
    }

    [Fact]
    public void GenericAxesKeepTheirIntermediateValues()
    {
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Controllers = [EmulationControllerState.Empty with
            {
                DeviceId = "pad", LeftTrigger = 8192,
                Controls = new(new Dictionary<string, float> { ["Axis0"] = .15f, ["Axis17"] = .625f })
            }]
        };
        Assert.Equal(-.7f, EmulationSdk.PeripheralProcessing.ReadAxis(
            EmulationSdk.PeripheralProcessing.ResolveAxisSource("Controller:pad:Axis0"), snapshot), 5);
        Assert.Equal(.25f, EmulationSdk.PeripheralProcessing.ReadAxis(
            EmulationSdk.PeripheralProcessing.ResolveAxisSource("Controller:pad:Axis17"), snapshot));
    }

    [Fact]
    public void SystemPointerReadsOnlyTheAggregateAndExplicitAxis()
    {
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Pointer = new(3, -4, 0, false, false, false),
            Pointers = [new(100, 200, 0, false, false, false) { DeviceId = "mouse" }]
        };
        Assert.Equal(3, EmulationSdk.PeripheralProcessing.ReadSystemPointerMovement("Mouse:X", snapshot));
        Assert.Equal(-4, EmulationSdk.PeripheralProcessing.ReadSystemPointerMovement("Mouse:Y", snapshot));
        Assert.Equal(0, EmulationSdk.PeripheralProcessing.ReadSystemPointerMovement("Mouse:mouse:X", snapshot));
        Assert.Equal(0, EmulationSdk.PeripheralProcessing.ReadSystemPointerMovement(null, snapshot));
    }

    [Fact]
    public void PointerScalingPreservesFractionsAndHandlesIntegerExtremes()
    {
        var state = new EmulationInputAxisState();
        Assert.Equal(0, EmulationSdk.PeripheralProcessing.ScalePointerMovement(1, 50, false, ref state));
        Assert.Equal(50, state.Remainder);
        Assert.Equal(1, EmulationSdk.PeripheralProcessing.ScalePointerMovement(1, 50, false, ref state));
        Assert.Equal(0, state.Remainder);
        Assert.Equal(0, EmulationSdk.PeripheralProcessing.ScalePointerMovement(1, 50, true, ref state));
        Assert.Equal(-1, EmulationSdk.PeripheralProcessing.ScalePointerMovement(1, 50, true, ref state));
        Assert.Equal(int.MaxValue, EmulationSdk.PeripheralProcessing.ScalePointerMovement(int.MinValue, 100, true, ref state));
        Assert.Equal(int.MinValue, EmulationSdk.PeripheralProcessing.ScalePointerMovement(int.MinValue, int.MaxValue, false, ref state));
        Assert.Throws<ArgumentOutOfRangeException>(() => EmulationSdk.PeripheralProcessing.ScalePointerMovement(1, 0, false, ref state));
    }
}
