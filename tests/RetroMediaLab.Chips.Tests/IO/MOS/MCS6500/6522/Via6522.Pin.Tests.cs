using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using Via6522Constants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Constants.Via6522Constants;

namespace RetroMediaLab.Chips.Tests.IO.MOS.MCS6500.Chip6522;

public sealed class Via6522PinTests
{
    [Fact]
    public void EveryPcrCombinationExposesWhichControlPinsAreDriven()
    {
        foreach (var a in Enum.GetValues<ViaControlMode>())
        foreach (var b in Enum.GetValues<ViaControlMode>())
        {
            var via = new Via6522();
            var notifications = new List<ViaControlOutputs>();
            via.ControlOutputsChanged = notifications.Add;
            via.Write(Via6522Constants.Peripheral, (byte)((int)a << Via6522Constants.Ca2ModeShift | (int)b << Via6522Constants.Cb2ModeShift));
            var expected = (a >= ViaControlMode.HandshakeOutput ? ViaControlOutputs.Ca2 : ViaControlOutputs.None)
                | (b >= ViaControlMode.HandshakeOutput ? ViaControlOutputs.Cb2 : ViaControlOutputs.None);
            Assert.Equal(expected, via.ControlOutputs);
            if (expected == ViaControlOutputs.None) Assert.Empty(notifications);
            else Assert.Equal(new[] { expected }, notifications);
        }
    }

    [Fact]
    public void SerialModesSelectTheClockAndDataDirectionsWithoutChangingPortA()
    {
        foreach (var mode in Enum.GetValues<ViaShiftMode>())
        {
            var via = new Via6522();
            via.Write(Via6522Constants.Peripheral, (byte)((int)ViaControlMode.HighOutput << Via6522Constants.Ca2ModeShift));
            via.Write(Via6522Constants.Auxiliary, (byte)((int)mode << Via6522Constants.ShiftModeShift));
            via.Write(Via6522Constants.Shift, 0);
            var clockOutput = mode is ViaShiftMode.InputTimer2 or ViaShiftMode.InputSystemClock
                or ViaShiftMode.OutputTimer2Continuous or ViaShiftMode.OutputTimer2 or ViaShiftMode.OutputSystemClock;
            var dataOutput = mode >= ViaShiftMode.OutputTimer2Continuous;
            var expected = ViaControlOutputs.Ca2 | (clockOutput ? ViaControlOutputs.Cb1 : ViaControlOutputs.None)
                | (dataOutput ? ViaControlOutputs.Cb2 : ViaControlOutputs.None);
            Assert.Equal(expected, via.ControlOutputs);
        }
    }

    [Fact]
    public void ReleasingPcrOutputsRestoresTheLevelsStillAppliedByTheExternalCircuit()
    {
        var via = new Via6522();
        via.SetCa2(true);
        via.SetCb2(true);
        via.Write(Via6522Constants.Peripheral, (byte)((int)ViaControlMode.LowOutput << Via6522Constants.Ca2ModeShift
            | (int)ViaControlMode.LowOutput << Via6522Constants.Cb2ModeShift));
        Assert.False(via.Ca2);
        Assert.False(via.Cb2);
        var released = false;
        via.ControlOutputsChanged = outputs =>
        {
            Assert.Equal(ViaControlOutputs.None, outputs);
            Assert.True(via.Ca2);
            Assert.True(via.Cb2);
            released = true;
        };
        via.Write(Via6522Constants.Peripheral, 0);
        Assert.True(released);
    }

    [Fact]
    public void FiniteSerialOutputPublishesTheReturnOfCb2ToAnInputPcr()
    {
        var via = new Via6522();
        via.SetCb2(true);
        via.Write(Via6522Constants.Auxiliary, (byte)((int)ViaShiftMode.OutputSystemClock << Via6522Constants.ShiftModeShift));
        var notifications = new List<ViaControlOutputs>();
        via.ControlOutputsChanged = notifications.Add;
        via.Write(Via6522Constants.Shift, 0);
        for (var cycle = 0; cycle < 18; cycle++) via.Tick();
        Assert.Equal(new[] { ViaControlOutputs.Cb1 | ViaControlOutputs.Cb2, ViaControlOutputs.Cb1 }, notifications);
        Assert.True(via.Cb2);
    }

    [Fact]
    public void ResetReleasesAllControlOutputsWithoutClearingTheExternalInputs()
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Peripheral, (byte)((int)ViaControlMode.LowOutput << Via6522Constants.Ca2ModeShift));
        via.Write(Via6522Constants.Auxiliary, (byte)((int)ViaShiftMode.OutputSystemClock << Via6522Constants.ShiftModeShift));
        via.Write(Via6522Constants.Shift, 0);
        for (var cycle = 0; cycle < 3; cycle++) via.Tick();
        via.SetCa2(true);
        via.SetCb2(true);
        via.SetCb1(true);
        var notifications = new List<ViaControlOutputs>();
        via.ControlOutputsChanged = notifications.Add;
        via.Reset();
        Assert.Equal(new[] { ViaControlOutputs.None }, notifications);
        Assert.Equal(ViaControlOutputs.None, via.ControlOutputs);
        Assert.True(via.Ca2);
        Assert.True(via.Cb1);
        Assert.True(via.Cb2);
        Assert.Equal(0, via.Read(Via6522Constants.Flags));
    }
}
