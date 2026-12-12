using System.Reflection;
using System.Windows.Input;
using RetroMediaLab.App.Controllers.Emulation.Input;
using RetroMediaLab.App.Enums.Input;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralCaptureTests
{
    [Fact]
    public void CaptureUsesFiveSecondsAndCompletesOnRelease()
    {
        using var capture = new InputBindingCapture("A", InputCaptureSources.Keyboard, true);
        Assert.InRange(capture.Remaining.TotalSeconds, 4, 5);
        Assert.True(capture.PressKey(Key.A, ModifierKeys.None, null));
        Assert.Null(capture.ReadCompletedBinding());
        capture.ReleaseKey(Key.A);
        Assert.Equal("Keyboard:A", capture.ReadCompletedBinding());
    }

    [Fact]
    public void SystemMouseCaptureDoesNotQualifyDevicesOrPollMovement()
    {
        using var capture = new InputBindingCapture("A", InputCaptureSources.Mouse, true);
        capture.PollControllers(_ => throw new InvalidOperationException());
        Assert.Null(capture.ReadCompletedBinding());
        capture.PressSource("Mouse:Left");
        capture.ReleaseSource("Mouse:Left");
        Assert.Equal("Mouse:Left", capture.ReadCompletedBinding());
    }

    [Fact]
    public void ReleasedCommandAfterExpiryIsNotCommitted()
    {
        using var capture = new InputBindingCapture("A", InputCaptureSources.Keyboard, true);
        capture.PressKey(Key.A, ModifierKeys.None, null);
        typeof(InputBindingCapture).GetField("_startedAt", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(capture, System.Diagnostics.Stopwatch.GetTimestamp() - 6 * System.Diagnostics.Stopwatch.Frequency);
        capture.ReleaseKey(Key.A);
        Assert.Null(capture.ReadCompletedBinding());
    }

}
