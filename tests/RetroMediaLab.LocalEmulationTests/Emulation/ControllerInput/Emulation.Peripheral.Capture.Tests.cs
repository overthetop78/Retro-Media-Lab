using System.Reflection;
using System.Windows.Input;
using RetroMediaLab.App.Controllers.Emulation.Input;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.App.ViewModels.Input;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralCaptureTests
{
    [Fact]
    public void PeripheralCaptureUsesFiveSecondsAndNoMidi()
    {
        using var capture = new InputBindingCapture("A", InputCaptureSources.Keyboard, true, peripheralMode: true);
        Assert.InRange(capture.Remaining.TotalSeconds, 4, 5);
        Assert.Null(typeof(InputBindingCapture).GetField("_midi", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(capture));
        Assert.True(capture.PressKey(Key.A, ModifierKeys.None, null));
        Assert.Null(capture.ReadCompletedBinding());
        capture.ReleaseKey(Key.A);
        Assert.Equal("Keyboard:A", capture.ReadCompletedBinding());
    }

    [Fact]
    public void SystemMouseCaptureDoesNotQualifyDevicesOrPollMovement()
    {
        using var capture = new InputBindingCapture("A", InputCaptureSources.Mouse, true, acceptsPointerMovement: true, peripheralMode: true);
        Assert.Equal("Mouse:Left", capture.CaptureMouseSource("Mouse:Left"));
        Assert.Equal("Mouse:WheelRight", capture.CaptureMouseSource("Mouse:WheelRight"));
        capture.PollControllers(_ => throw new InvalidOperationException());
        Assert.Null(capture.ReadCompletedBinding());
        capture.PressSource(capture.CaptureMouseSource("Mouse:Left"));
        capture.ReleaseMouseSource("Mouse:Left");
        Assert.Equal("Mouse:Left", capture.ReadCompletedBinding());
    }

    [Fact]
    public void ReleasedCommandAfterExpiryIsNotCommitted()
    {
        using var capture = new InputBindingCapture("A", InputCaptureSources.Keyboard, true, peripheralMode: true);
        capture.PressKey(Key.A, ModifierKeys.None, null);
        typeof(InputBindingCapture).GetField("_deadlineUtc", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(capture, DateTime.UtcNow.AddSeconds(-1));
        capture.ReleaseKey(Key.A);
        Assert.Null(capture.ReadCompletedBinding());
    }

    [Theory]
    [InlineData(false, "Controller:pad:LeftStickRight")]
    [InlineData(true, "Keyboard:B")]
    public void OppositeDirectionIsOnlyAssignedInLegacyMode(bool peripheralMode, string expected)
    {
        var rows = new InputBindingRows { PeripheralMode = peripheralMode };
        rows.SetRows([new("Left", "Left", "", "Left") { OppositeDirectionId = "Right" },
            new("Right", "Right", "", "Right")],
            new Dictionary<string, string> { ["Left"] = "Controller:pad:LeftStickLeft", ["Right"] = "Keyboard:B" }, null);
        InputBindingRow row = rows.Find("Left")!;
        rows.ApplyOppositeAxisBinding(row);
        Assert.Equal(expected, rows.Find("Right")!.Binding);
    }
}
