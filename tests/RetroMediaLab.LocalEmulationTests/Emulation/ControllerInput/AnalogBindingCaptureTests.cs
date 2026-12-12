using RetroMediaLab.App.Functions.Input.Bindings;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.Views.Controls.Emulation.Input;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Tests.Application.TestInfrastructure;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

[Collection("WPF")]
public sealed class AnalogBindingCaptureTests(StaExecutionScenarios sta)
{
    [Fact]
    public void GenericAxisCaptureUsesItsStartingPosition()
    {
        var baseline = EmulationControllerState.Empty with { Controls = new(new Dictionary<string, float> { ["Axis0"] = .5f }) };
        foreach (var position in new[] { .55f, .65f, .75f })
        {
            var current = baseline with { Controls = new(new Dictionary<string, float> { ["Axis0"] = position }) };
            Assert.Null(ControllerBindingCaptureFunctions.NewlyMovedGenericAxis(current, baseline));
        }
        var moved = baseline with { Controls = new(new Dictionary<string, float> { ["Axis0"] = .9f }) };
        Assert.Equal("Axis0Positive", ControllerBindingCaptureFunctions.NewlyMovedGenericAxis(moved, baseline));
    }

    [Theory]
    [InlineData("Controller:pad:LeftStickLeft", "Keyboard:B")]
    [InlineData("Controller:pad:Axis0Negative", "Keyboard:B")]
    [InlineData("Keyboard:A", "Keyboard:B")]
    [InlineData("Controller:pad:ButtonA", "Keyboard:B")]
    public Task CapturedDirectionsRemainIndependent(string captured, string expected) => sta.Run(() =>
    {
        var editor = new InputBindingEditor();
        try
        {
            editor.ConfigureCaptureSources(InputCaptureSources.Keyboard, true);
            editor.SetRows([
                new("Left", "Left", string.Empty) { OppositeDirectionId = "Right" },
                new("Right", "Right", string.Empty) { OppositeDirectionId = "Left" }
            ], new Dictionary<string, string> { ["Left"] = string.Empty, ["Right"] = "Keyboard:B" });
            Assert.True(editor.SelectAndStartCapture("Left"));
            Assert.True(editor.CapturePhysicalSourceDown(captured));
            Assert.True(editor.CapturePhysicalSourceUp(captured));
            Assert.Equal(captured, editor.Rows[0].Binding);
            Assert.Equal(expected, editor.Rows[1].Binding);
        }
        finally
        {
            editor.CancelPendingCapture();
            editor.SetRows([], null);
        }

    });
}
