using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class EmulationPeripheralProjectionTests
{
    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void InvalidPreparedAnalogAxisRemainsNeutral(float value)
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(Prepare(EmulationInputAxisMode.Analog, "Controller:pad:Axis0"));
        processing.Project(frame, EmulationInputSnapshot.Empty with
        {
            Controllers =
            [
                EmulationControllerState.Empty with
                {
                    DeviceId = "pad",
                    Controls = new(new Dictionary<string, float> { ["Axis0"] = value })
                }
            ]
        });
        Assert.Equal(0f, frame.Ports[0].GetAxis("X"));
        Assert.Equal(0f, frame.Ports[1].GetAxis("X"));
    }

    private static IReadOnlyList<EmulationPeripheralPreparedPort> Prepare(EmulationInputAxisMode mode, string source, int sensitivity = 100)
    {
        var device = new EmulationPeripheralDefinition("Device", "Device",
            [new("Minus", "Minus", "Keyboard:A"), new("Plus", "Plus", "Keyboard:B")])
        {
            DefaultPointerSettings = new() { SensitivityPercent = sensitivity },
            AxisDefinitions = [new("X", "X", mode)
            {
                NegativeCommandId = "Minus", PositiveCommandId = "Plus", DefaultAxisBinding = source
            }]
        };
        return EmulationSdk.PeripheralProcessing.Prepare(new(
            [new("Port1", "Port", ["Device"]) { DefaultPeripheralId = "Device" },
             new("Port2", "Port", ["Device"]) { DefaultPeripheralId = "Device" }], [device], new()));
    }

    [Theory]
    [InlineData(false, false, .25f)]
    [InlineData(true, false, -1f)]
    [InlineData(false, true, 1f)]
    [InlineData(true, true, 0f)]
    public void ProjectionExposesCommandsAndAnalogPriorityByIdAndIndex(bool negative, bool positive, float expected)
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(Prepare(EmulationInputAxisMode.Analog, "Controller:pad:Axis0"));
        var keys = new HashSet<EmulationKey>();
        if (negative) keys.Add(EmulationKey.A);
        if (positive) keys.Add(EmulationKey.B);
        processing.Project(frame, EmulationInputSnapshot.Empty with
        {
            Keys = keys,
            Controllers = [EmulationControllerState.Empty with
            {
                DeviceId = "pad", Controls = new(new Dictionary<string, float> { ["Axis0"] = .625f })
            }]
        });
        var port = frame.GetPort("Port1")!;
        Assert.Same(port, frame.GetPort(0));
        Assert.Equal(expected, port.GetAxis("X"));
        Assert.Equal(expected, port.GetAxis(port.GetAxisIndex("X")));
        Assert.Equal(negative, port.IsPressed("Minus"));
        Assert.Equal(positive ? 1f : 0f, port.GetInput(port.GetInputIndex("Plus")));
        Assert.Equal(0, port.GetMovement("X"));
        Assert.Null(frame.GetPort(-1));
        Assert.Null(frame.GetPort("Missing"));
        Assert.Equal(-1, port.GetInputIndex("Missing"));
        Assert.Equal(-1, port.GetAxisIndex("Missing"));
        Assert.Equal(0f, port.GetInput(-1));
        Assert.Equal(0f, port.GetAxis(int.MaxValue));
        Assert.Equal(0, port.GetMovement(-1));
    }

    [Fact]
    public void RelativeProjectionKeepsFractionsSeparateFromDigitalSpeed()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(Prepare(EmulationInputAxisMode.Relative, "Mouse:X", 50));
        var input = EmulationInputSnapshot.Empty with { Pointer = new(1, 0, 0, false, false, false) };
        processing.Project(frame, input);
        Assert.Equal(0, frame.Ports[0].GetMovement("X"));
        processing.Project(frame, input);
        Assert.Equal(1, frame.Ports[0].GetMovement("X"));
        Assert.Equal(0f, frame.Ports[0].GetAxis("X"));
        Assert.Equal(1, frame.Ports[0].ConsumeMovement("X"));
        processing.Project(frame, input with { Keys = new HashSet<EmulationKey> { EmulationKey.B } });
        Assert.Equal(0, frame.Ports[0].GetMovement("X"));
        Assert.Equal(1f, frame.Ports[0].GetAxis("X"));
        processing.Project(frame, input with { Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.B } });
        Assert.Equal(0f, frame.Ports[0].GetAxis("X"));
        Assert.Equal(0, frame.Ports[0].GetMovement("X"));
        processing.Project(frame, EmulationInputSnapshot.Empty);
        Assert.Equal(0, frame.Ports[0].GetMovement("X"));
    }

    [Fact]
    public void AbsolutePointerDeltasAreIsolatedByFrameAndPersistUntilConsumed()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var prepared = Prepare(EmulationInputAxisMode.Absolute, "Mouse:X");
        var first = processing.CreateFrameState(prepared);
        var second = processing.CreateFrameState(prepared);
        Assert.NotSame(first.Ports[0], first.Ports[1]);
        Assert.NotSame(first.Ports[0], second.Ports[0]);
        processing.Project(first, EmulationInputSnapshot.Empty with { Pointer = new(1, 0, 0, false, false, false) });
        Assert.Equal(1, first.Ports[0].GetMovement("X"));
        Assert.Equal(0, second.Ports[0].GetMovement("X"));
        processing.Project(first, EmulationInputSnapshot.Empty);
        Assert.Equal(1, first.Ports[0].ConsumeMovement("X"));
        processing.Project(first, EmulationInputSnapshot.Empty with { Pointer = new(int.MaxValue, 0, 0, false, false, false) });
        Assert.Equal(int.MaxValue, first.Ports[0].GetMovement("X"));
        processing.ResetFrameState(first);
        Assert.Equal(0f, first.Ports[0].GetAxis("X"));
        Assert.Equal(0f, first.Ports[0].GetInput("Plus"));
        Assert.Equal(0, first.Ports[0].GetMovement("X"));
    }

    [Fact]
    public void ResetClearsFractionalMovementAndDisconnectedAnalogReturnsToNeutral()
    {
        var processing = EmulationSdk.PeripheralProcessing;
        var frame = processing.CreateFrameState(Prepare(EmulationInputAxisMode.Relative, "Mouse:X", 50));
        var input = EmulationInputSnapshot.Empty with { Pointer = new(1, 0, 0, false, false, false) };
        processing.Project(frame, input);
        processing.ResetFrameState(frame);
        processing.Project(frame, input);
        Assert.Equal(0, frame.Ports[0].GetMovement("X"));
        frame = processing.CreateFrameState(Prepare(EmulationInputAxisMode.Analog, "Controller:pad:Axis0"));
        processing.Project(frame, input with { Controllers = [EmulationControllerState.Empty with { DeviceId = "pad", Controls = new(new Dictionary<string, float> { ["Axis0"] = 1f }) }] });
        Assert.Equal(1f, frame.Ports[0].GetAxis("X"));
        processing.Project(frame, EmulationInputSnapshot.Empty);
        Assert.Equal(0f, frame.Ports[0].GetAxis("X"));
    }
}
