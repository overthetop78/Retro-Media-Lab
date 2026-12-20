using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using Via6522Constants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Constants.Via6522Constants;

namespace RetroMediaLab.Chips.Tests.IO.MOS.MCS6500.Chip6522;

public sealed class Via6522TransitionsTests
{
    [Theory]
    [InlineData(ViaControlMode.HandshakeOutput, false)]
    [InlineData(ViaControlMode.HandshakeOutput, true)]
    [InlineData(ViaControlMode.PulseOutput, false)]
    [InlineData(ViaControlMode.PulseOutput, true)]
    public void PortAReadReturnsThePreviousByteBeforeItsAcknowledgementMakesThePeerSendAnother(ViaControlMode mode, bool latch)
    {
        const byte first = 0xa5;
        const byte next = 0x59;
        var data = first;
        var via = new Via6522 { ReadPortA = () => data };
        via.Write(Via6522Constants.Auxiliary, latch ? Via6522Constants.LatchA : (byte)0);
        via.Write(Via6522Constants.Peripheral, (byte)(Via6522Constants.Ca1Rising | (int)mode << Via6522Constants.Ca2ModeShift));
        via.SetCa1(true);
        via.SetCa1(false);
        var acknowledgements = 0;
        via.Ca2PinsChanged = level =>
        {
            if (level) return;
            acknowledgements++;
            data = next;
            via.SetCa1(true);
        };
        Assert.Equal(first, via.Read(Via6522Constants.PortANoHandshake));
        Assert.Equal(0, acknowledgements);
        Assert.Equal(first, via.Read(Via6522Constants.PortA));
        Assert.Equal(1, acknowledgements);
        Assert.NotEqual(0, via.Read(Via6522Constants.Flags) & Via6522Constants.Ca1Interrupt);
        Assert.Equal(next, via.Read(Via6522Constants.PortANoHandshake));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WritingAcrAfterTheOneShotDoesNotRearmTimer1(bool continuous)
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Auxiliary, Via6522Constants.Timer1Pb7);
        via.Write(Via6522Constants.Enable, Via6522Constants.InterruptSummary | Via6522Constants.Timer1Interrupt);
        via.Write(Via6522Constants.Timer1Low, 1);
        via.Write(Via6522Constants.Timer1High, 0);
        for (var cycle = 0; cycle < 3; cycle++) via.Tick();
        Assert.True(via.Irq);
        via.Write(Via6522Constants.Flags, Via6522Constants.Timer1Interrupt);
        via.Write(Via6522Constants.Auxiliary, continuous ? (byte)(Via6522Constants.Timer1Pb7 | Via6522Constants.Timer1Continuous) : Via6522Constants.Timer1Pb7);
        for (var cycle = 0; cycle < 12; cycle++)
        {
            via.Tick();
            Assert.False(via.Irq);
            Assert.NotEqual(0, via.Read(Via6522Constants.PortB) & Via6522Constants.Pb7);
        }
        via.Write(Via6522Constants.Timer1High, 0);
        for (var cycle = 0; cycle < 3; cycle++) via.Tick();
        Assert.True(via.Irq);
    }

    [Fact]
    public void ExternalInputUsesTheDataHeldDuringTheSystemCycleAfterTheClockEdge()
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Auxiliary, (byte)((int)ViaShiftMode.InputExternalClock << Via6522Constants.ShiftModeShift));
        via.Write(Via6522Constants.Shift, 0);
        for (var bit = 0; bit < Via6522Constants.ShiftBitCount; bit++)
        {
            via.SetCb2(false);
            via.SetCb1(false);
            via.SetCb1(true);
            via.SetCb2(true);
            via.Tick();
        }
        Assert.Equal(byte.MaxValue, via.Read(Via6522Constants.Shift));
    }

    [Fact]
    public void ExternalSerialInputSamplesCb2OnTheFollowingSystemCycleAndContinuesAcrossBytes()
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Auxiliary, (byte)((int)ViaShiftMode.InputExternalClock << Via6522Constants.ShiftModeShift));
        via.Write(Via6522Constants.Enable, Via6522Constants.InterruptSummary | Via6522Constants.ShiftInterrupt);
        via.Write(Via6522Constants.Shift, 0);
        for (var bit = 0; bit < Via6522Constants.ShiftBitCount; bit++)
        {
            via.SetCb2(false);
            via.SetCb1(false);
            via.SetCb1(true);
            Assert.False(via.Irq);
            via.SetCb2(true);
            via.Tick();
            Assert.Equal(bit == Via6522Constants.ShiftBitCount - 1, via.Irq);
        }

        // Clear only IFR: external input must continue without rearming SR.
        via.Write(Via6522Constants.Flags, Via6522Constants.ShiftInterrupt);
        const byte secondByte = 0xa6;
        for (var bit = Via6522Constants.ShiftBitCount - 1; bit >= 0; bit--)
        {
            via.SetCb1(false);
            via.SetCb2((secondByte & (1 << bit)) != 0);
            via.SetCb1(true);
            Assert.False(via.Irq);
            via.Tick();
            Assert.Equal(bit == 0, via.Irq);
        }
        Assert.Equal(secondByte, via.Read(Via6522Constants.Shift));
        Assert.False(via.Irq);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ResetReadWriteAndModeChangeCancelAnUnconsumedExternalShiftEdge(int operation)
    {
        const byte initialValue = 0xaa;
        const byte replacementValue = 0x55;
        var via = new Via6522();
        via.Write(Via6522Constants.Auxiliary, (byte)((int)ViaShiftMode.InputExternalClock << Via6522Constants.ShiftModeShift));
        via.Write(Via6522Constants.Shift, initialValue);
        via.SetCb2(true);
        via.SetCb1(true);
        switch (operation)
        {
            case 0: via.Reset(); break;
            case 1: Assert.Equal(initialValue, via.Read(Via6522Constants.Shift)); break;
            case 2: via.Write(Via6522Constants.Shift, replacementValue); break;
            case 3: via.Write(Via6522Constants.Auxiliary, 0); break;
        }
        via.Tick();
        Assert.Equal(operation == 2 ? replacementValue : initialValue, via.Read(Via6522Constants.Shift));
        Assert.Equal(0, via.Read(Via6522Constants.Flags) & Via6522Constants.ShiftInterrupt);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cb1InterruptAndPortBLatchRemainOperationalInEverySerialMode(bool rising)
    {
        foreach (var mode in Enum.GetValues<ViaShiftMode>())
        {
            const byte sampledInputs = 0xa6;
            var inputs = sampledInputs;
            var via = new Via6522 { ReadPortB = () => inputs };
            via.Write(Via6522Constants.Peripheral, rising ? Via6522Constants.Cb1Rising : (byte)0);
            via.Write(Via6522Constants.Auxiliary, (byte)(((int)mode << Via6522Constants.ShiftModeShift) | Via6522Constants.LatchB));
            via.Write(Via6522Constants.Enable, Via6522Constants.InterruptSummary | Via6522Constants.Cb1Interrupt);
            via.Write(Via6522Constants.Timer2Low, 0);
            via.Write(Via6522Constants.Shift, 0);
            via.Write(Via6522Constants.Flags, Via6522Constants.InterruptMask);

            if (mode is ViaShiftMode.Disabled or ViaShiftMode.InputExternalClock or ViaShiftMode.OutputExternalClock)
            {
                via.SetCb1(!rising);
                via.Write(Via6522Constants.Flags, Via6522Constants.InterruptMask);
                via.SetCb1(rising);
            }
            else
            {
                var ticks = 0;
                while (!via.Irq && ticks++ < 10) via.Tick();
                Assert.InRange(ticks, 1, 9);
            }

            Assert.True(via.Irq);
            Assert.NotEqual(0, via.Read(Via6522Constants.Flags) & Via6522Constants.Cb1Interrupt);
            inputs = 0;
            Assert.Equal(sampledInputs, via.Read(Via6522Constants.PortB));
            Assert.False(via.Irq);
        }
    }

    [Fact]
    public void ExternalCb1ChangesDoNotTriggerFlagsWhileTheViaDrivesTheClock()
    {
        foreach (var mode in new[] { ViaShiftMode.InputTimer2, ViaShiftMode.InputSystemClock,
                     ViaShiftMode.OutputTimer2Continuous, ViaShiftMode.OutputTimer2, ViaShiftMode.OutputSystemClock })
        {
            var via = new Via6522();
            via.Write(Via6522Constants.Auxiliary, (byte)((int)mode << Via6522Constants.ShiftModeShift));
            via.Write(Via6522Constants.Flags, Via6522Constants.InterruptMask);
            via.SetCb1(true);
            via.SetCb1(false);
            Assert.Equal(0, via.Read(Via6522Constants.Flags));
            Assert.True(via.Cb1);
        }
    }

    [Theory]
    [InlineData(ViaControlMode.HandshakeOutput)]
    [InlineData(ViaControlMode.PulseOutput)]
    public void EveryShiftModeTransitionPreservesThePortAControlSequence(ViaControlMode controlMode)
    {
        foreach (var previous in Enum.GetValues<ViaShiftMode>())
        foreach (var next in Enum.GetValues<ViaShiftMode>())
        {
            var via = new Via6522();
            via.Write(Via6522Constants.Peripheral, (byte)(((int)controlMode << Via6522Constants.Ca2ModeShift) | Via6522Constants.Ca1Rising));
            via.Write(Via6522Constants.Auxiliary, (byte)((int)previous << Via6522Constants.ShiftModeShift));
            via.Read(Via6522Constants.PortA);
            Assert.False(via.Ca2);

            via.Write(Via6522Constants.Auxiliary, (byte)((int)next << Via6522Constants.ShiftModeShift));
            Assert.False(via.Ca2);
            via.Tick();
            Assert.False(via.Ca2);
            via.Tick();
            Assert.Equal(controlMode == ViaControlMode.PulseOutput, via.Ca2);
            via.SetCa1(true);
            Assert.True(via.Ca2);
        }
    }

    [Fact]
    public void CapturedPortBInputsRemainSeparateFromItsLiveOutputLatch()
    {
        const byte capturedInputs = 0xa5;
        const byte initialOutput = 0x3c;
        const byte changedOutput = 0xc3;
        for (var direction = 0; direction <= byte.MaxValue; direction++)
        {
            var inputs = capturedInputs;
            var via = new Via6522 { ReadPortA = () => inputs, ReadPortB = () => inputs };
            via.Write(Via6522Constants.DirectionA, (byte)direction);
            via.Write(Via6522Constants.DirectionB, (byte)direction);
            via.Write(Via6522Constants.PortANoHandshake, initialOutput);
            via.Write(Via6522Constants.PortB, initialOutput);
            via.Write(Via6522Constants.Auxiliary, Via6522Constants.LatchA | Via6522Constants.LatchB);
            via.Write(Via6522Constants.Peripheral, Via6522Constants.Ca1Rising | Via6522Constants.Cb1Rising);
            via.SetCa1(true);
            via.SetCb1(true);

            inputs = unchecked((byte)~capturedInputs);
            via.Write(Via6522Constants.PortANoHandshake, changedOutput);
            via.Write(Via6522Constants.PortB, changedOutput);
            Assert.Equal((byte)(capturedInputs & (initialOutput | ~direction)), via.Read(Via6522Constants.PortANoHandshake));
            Assert.Equal((byte)((capturedInputs & ~direction) | (changedOutput & direction)), via.Read(Via6522Constants.PortB));

            // A new active edge captures new inputs even if the previous CA1 flag remains set.
            via.SetCa1(false);
            via.SetCb1(false);
            via.SetCa1(true);
            via.SetCb1(true);
            Assert.Equal((byte)(inputs & (changedOutput | ~direction)), via.Read(Via6522Constants.PortANoHandshake));
            Assert.Equal((byte)((inputs & ~direction) | (changedOutput & direction)), via.Read(Via6522Constants.PortB));
        }
    }

    [Fact]
    public void EveryInterruptMaskCanBeEnabledDisabledAndAcknowledgedIndependently()
    {
        for (var mask = 0; mask <= Via6522Constants.InterruptMask; mask++)
        {
            var via = CreateWithEveryInterruptFlag();
            via.Write(Via6522Constants.Enable, (byte)(Via6522Constants.InterruptSummary | mask));
            Assert.Equal((byte)(Via6522Constants.InterruptSummary | mask), via.Read(Via6522Constants.Enable));
            Assert.Equal(mask != 0, via.Irq);
            via.Write(Via6522Constants.Enable, (byte)mask);
            Assert.False(via.Irq);
            Assert.Equal(Via6522Constants.InterruptMask, via.Read(Via6522Constants.Flags));

            via.Write(Via6522Constants.Enable, byte.MaxValue);
            via.Write(Via6522Constants.Flags, (byte)mask);
            var remaining = Via6522Constants.InterruptMask & ~mask;
            Assert.Equal(remaining != 0, via.Irq);
            Assert.Equal((byte)(remaining | (remaining != 0 ? Via6522Constants.InterruptSummary : 0)), via.Read(Via6522Constants.Flags));
            via.Write(Via6522Constants.Flags, Via6522Constants.InterruptSummary);
            Assert.Equal(remaining != 0, via.Irq);
        }
    }

    private static Via6522 CreateWithEveryInterruptFlag()
    {
        var via = new Via6522();
        via.SetCa1(true);
        via.SetCa1(false);
        via.SetCa2(true);
        via.SetCa2(false);
        via.SetCb1(true);
        via.SetCb1(false);
        via.SetCb2(true);
        via.SetCb2(false);
        via.Write(Via6522Constants.Auxiliary, (byte)((int)ViaShiftMode.OutputSystemClock << Via6522Constants.ShiftModeShift));
        via.Write(Via6522Constants.Shift, 0);
        via.Write(Via6522Constants.Timer1Low, 0);
        via.Write(Via6522Constants.Timer1High, 0);
        via.Write(Via6522Constants.Timer2Low, 0);
        via.Write(Via6522Constants.Timer2High, 0);
        for (var tick = 0; tick < 20; tick++) via.Tick();
        Assert.Equal(Via6522Constants.InterruptMask, via.Read(Via6522Constants.Flags));
        return via;
    }

    [Fact]
    public void DisablingTheShifterHoldsItsInterruptFlagLow()
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Auxiliary, 6 << Via6522Constants.ShiftModeShift);
        via.Write(Via6522Constants.Shift, 0xa6);
        for (var tick = 0; tick < 20; tick++) via.Tick();
        Assert.NotEqual(0, via.Read(Via6522Constants.Flags) & Via6522Constants.ShiftInterrupt);
        via.Write(Via6522Constants.Auxiliary, 0);
        Assert.Equal(0, via.Read(Via6522Constants.Flags) & Via6522Constants.ShiftInterrupt);
        for (var tick = 0; tick < 20; tick++) via.Tick();
        Assert.Equal(0, via.Read(Via6522Constants.Flags) & Via6522Constants.ShiftInterrupt);
    }

    [Theory]
    [InlineData(5, 6)]
    [InlineData(5, 7)]
    [InlineData(6, 6)]
    [InlineData(6, 7)]
    public void FiniteShiftOutputReturnsCb2ToThePcrLevel(int shiftMode, int controlMode)
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Peripheral, (byte)(controlMode << Via6522Constants.Cb2ModeShift));
        via.Write(Via6522Constants.Auxiliary, (byte)(shiftMode << Via6522Constants.ShiftModeShift));
        via.Write(Via6522Constants.Timer2Low, 0);
        via.Write(Via6522Constants.Shift, controlMode == 7 ? (byte)0 : byte.MaxValue);
        var ticks = 0;
        while ((via.Read(Via6522Constants.Flags) & Via6522Constants.ShiftInterrupt) == 0 && ticks++ < 100) via.Tick();
        Assert.InRange(ticks, 1, 99);
        Assert.Equal(controlMode == 7, via.Cb2);
    }

    [Fact]
    public void ShiftCompletionDoesNotCancelAParallelPortAPulse()
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Peripheral, (5 << Via6522Constants.Ca2ModeShift) | (7 << Via6522Constants.Cb2ModeShift));
        via.Write(Via6522Constants.Auxiliary, 6 << Via6522Constants.ShiftModeShift);
        var rising = 0;
        via.Cb1PinsChanged = high => { if (high && ++rising == Via6522Constants.ShiftBitCount) via.Write(Via6522Constants.PortA, 0); };
        via.Write(Via6522Constants.Shift, 0);
        var ticks = 0;
        while ((via.Read(Via6522Constants.Flags) & Via6522Constants.ShiftInterrupt) == 0 && ticks++ < 100) via.Tick();
        Assert.False(via.Ca2);
        Assert.True(via.Cb2);
        via.Tick();
        Assert.False(via.Ca2);
        via.Tick();
        Assert.True(via.Ca2);
    }

    [Fact]
    public void SwitchingToOneShotOnTheTimeoutDoesNotProduceAnExtraInterrupt()
    {
        var via = new Via6522();
        via.Write(Via6522Constants.Auxiliary, Via6522Constants.Timer1Continuous);
        via.Write(Via6522Constants.Timer1Low, 0);
        via.Write(Via6522Constants.Timer1High, 0);
        via.Tick(); via.Tick();
        Assert.NotEqual(0, via.Read(Via6522Constants.Flags) & Via6522Constants.Timer1Interrupt);
        via.Write(Via6522Constants.Auxiliary, 0);
        via.Tick();
        via.Read(Via6522Constants.Timer1Low);
        for (var tick = 0; tick < 5; tick++) via.Tick();
        Assert.Equal(0, via.Read(Via6522Constants.Flags) & Via6522Constants.Timer1Interrupt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ResetDoesNotChangeTheVoltageStillAppliedToControlInputs(bool portA)
    {
        var via = new Via6522();
        if (portA) { via.SetCa1(true); via.SetCa2(true); }
        else { via.SetCb1(true); via.SetCb2(true); }
        via.Reset();
        Assert.Equal(0, via.Read(Via6522Constants.Flags));
        if (portA) { via.SetCa1(false); via.SetCa2(false); }
        else { via.SetCb1(false); via.SetCb2(false); }
        Assert.Equal(portA ? Via6522Constants.Ca1Interrupt | Via6522Constants.Ca2Interrupt : Via6522Constants.Cb1Interrupt | Via6522Constants.Cb2Interrupt,
            via.Read(Via6522Constants.Flags) & Via6522Constants.InterruptMask);
    }

    [Fact]
    public void PortAPinNotificationsIncludeDirectionChangesAndReset()
    {
        var via = new Via6522();
        var values = new List<byte>();
        via.PortAPinsChanged = values.Add;
        via.Write(Via6522Constants.PortANoHandshake, 5);
        via.Write(Via6522Constants.DirectionA, byte.MaxValue);
        via.Write(Via6522Constants.DirectionA, 15);
        via.Reset();
        Assert.Equal(new byte[] { 255, 5, 245, 255 }, values);
    }
}
