using System.Text.Json;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.Intel.FDC.Chip8271;

public sealed class StateTests
{
    [Theory]
    [InlineData(2_000_000, 2_000_000)] [InlineData(2_000_000, 4_000_000)]
    [InlineData(4_000_000, 2_000_000)] [InlineData(8_000_000, 2_000_000)]
    [InlineData(3_500_000, 2_000_000)] [InlineData(2_000_000, 3_000_000)]
    public void ClockFractionsKeepTheLegacySerializedUnitsAndRemainders(int owner, int controller)
    {
        var chip = new Intel8271(owner, controller);
        int a = owner, b = controller;
        while (b != 0) { int remainder = a % b; a = b; b = remainder; }
        var state = chip.CaptureState() with
        {
            SerialFraction = 3L * a, WriteFraction = owner == a ? 0 : a,
            RegisterClockFraction = owner == controller ? 0 : a, ReadPulseGap = 5L * a
        };
        chip.RestoreState(state);
        Assert.Equal(JsonSerializer.Serialize(state), JsonSerializer.Serialize(chip.CaptureState()));
        Assert.Equal(owner, chip.InputClockFrequency); Assert.Equal(controller, chip.ControllerClockFrequency);
    }

    [Fact]
    public void NonDivisibleLegacyFractionsAndNonzeroEqualClockBusRemainderAreRejectedAtomically()
    {
        var chip = new Intel8271();
        var state = chip.CaptureState();
        var invalid = new[]
        {
            state with { SerialFraction = 1 }, state with { WriteFraction = 1 },
            state with { ReadPulseGap = 1 }, state with { RegisterClockFraction = 1 },
            state with { RegisterClockFraction = 2_000_000 }
        };
        foreach (var candidate in invalid)
        {
            Assert.Throws<ArgumentException>(() => chip.RestoreState(candidate));
            Assert.Equal(JsonSerializer.Serialize(state), JsonSerializer.Serialize(chip.CaptureState()));
        }
    }
    [Fact]
    public void IncomingReadPulsesDuringWritingOnlyUpdateThePhysicalLevel()
    {
        var chip = new Intel8271();
        chip.RestoreState(chip.CaptureState() with
        {
            Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Write,
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Writing
        });
        chip.SetDataWindow(true);
        for (int i = 0; i < 100; i++) { chip.SetUnseparatedData(true); chip.SetUnseparatedData(false); }
        chip.SetUnseparatedData(true);
        var state = chip.CaptureState();
        Assert.True(state.ReadDataLevel); Assert.False(state.ReadPulseSeen);
        Assert.False(state.SerialClockStarted); Assert.False(state.ClockPulse); Assert.False(state.DataPulse);
        Assert.Equal(0, state.SerialFraction); Assert.Equal(0, state.SerialZeroBits);
    }

    [Fact]
    public void FmSynchronizationZeroCounterSaturatesAfterTheThreshold()
    {
        var chip = new Intel8271();
        chip.RestoreState(chip.CaptureState() with
        {
            Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Read,
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.SearchId,
            SerialZeroBits = 15
        });
        var receive = typeof(Intel8271).GetMethod("ReceiveFmBit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.CreateDelegate<Action<bool, bool>>(chip);
        for (int bit = 0; bit < 10000; bit++) receive(true, false);
        Assert.Equal(16, chip.CaptureState().SerialZeroBits);
        Assert.True(chip.CaptureState().SerialSyncArmed);
    }
    [Fact]
    public void ResetNotificationsSeeAssertedResetAndPreservePhysicalInputsAndTime()
    {
        var chip = new Intel8271();
        var active = chip.CaptureState() with
        {
            Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Read,
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Data,
            AwaitingData = true, DataRequest = true, Status = 0x8c, UnloadCount = 3,
            PhysicalTracks = [7, 9], ExternalCount = true, InputClockCount = 42,
            ReadyInputs = [true, false], SectorSize = 128
        };
        chip.RestoreState(active);
        int notices = 0;
        void Check()
        {
            notices++;
            Assert.True(chip.ResetAsserted); Assert.False(chip.Active); Assert.False(chip.Drq); Assert.False(chip.Nmi);
            var state = chip.CaptureState();
            Assert.Equal(0, state.UnloadCount); Assert.Equal(new[] { 7, 9 }, state.PhysicalTracks);
            Assert.True(state.ExternalCount); Assert.Equal(42, state.InputClockCount);
            Assert.Equal(active.ReadyInputs, state.ReadyInputs);
        }
        chip.DriveSignalsChanged += Check; chip.NmiChanged = _ => Check();
        chip.SetReset(true);
        Assert.True(notices > 0);
        Assert.Equal(0, chip.Read(0));
    }

    [Fact]
    public void ResetFromAWriteDataEdgeCannotResumeTheOldWord()
    {
        var chip = new Intel8271();
        chip.RestoreState(chip.CaptureState() with
        {
            Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Write,
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Writing,
            WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase.Payload,
            WriteHalfBit = 0, WriteHalfDelay = 0, WriteWord = 0x8000, WritePulseAge = -1
        });
        chip.WriteDataChanged += high => { if (high) chip.SetReset(true); };
        chip.Tick();
        Assert.True(chip.ResetAsserted); Assert.False(chip.Active); Assert.False(chip.WriteData);
        Assert.Equal(16, chip.CaptureState().WriteHalfBit);
        chip.RestoreState(chip.CaptureState());
    }

    [Fact]
    public void LegacyScanStateWithBufferedPendingByteResumesUsingTheDataRegister()
    {
        var chip = new Intel8271();
        byte[] buffer = new byte[128]; buffer[5] = 0x5a;
        var state = chip.CaptureState() with
        {
            Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Scan,
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Data,
            Buffer = buffer, Data = 0x5a, Offset = 5, SerialPayloadOffset = 5, SectorSize = 128,
            AwaitingData = true, DataRequest = true, Status = 0x80,
            Parameters = [0, 1, 1, 0, 1], ScanMatches = true, ScanEqual = true
        };
        chip.RestoreState(state);
        chip.Write(4, 0x5a);
        var after = chip.CaptureState();
        Assert.False(chip.Drq); Assert.Equal(6, after.Offset);
        Assert.Equal(RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.ScanTail, after.Phase);
        Assert.Equal(2, after.ScanResult);
        Assert.Equal(buffer, after.Buffer);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LateDmaCannotRearmTheSerialPhaseOnTheFinalByte(bool header)
    {
        var chip = new Intel8271();
        var before = chip.CaptureState() with
        {
            Phase = header ? RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Id : RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Read,
            SerialPhase = header ? RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Header : RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Data,
            Command = header ? (byte)0x1b : (byte)0x12,
            SerialFieldOffset = header ? 3 : 0,
            SerialPayloadOffset = 127,
            SectorSize = 128,
            AwaitingData = true,
            DataRequest = true,
            Status = 0x80
        };
        chip.RestoreState(before);
        var receive = typeof(Intel8271).GetMethod("SerialByte", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.CreateDelegate<Action<byte>>(chip);
        receive(0x5a);
        Assert.False(chip.Active);
        Assert.False(chip.Drq);
        Assert.True(chip.Nmi);
        var ended = chip.CaptureState();
        Assert.Equal(RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Inactive, ended.SerialPhase);
        Assert.Equal(before.SerialPayloadOffset, ended.SerialPayloadOffset);
        Assert.Equal(before.SerialFieldOffset, ended.SerialFieldOffset);
        chip.Tick();
        Assert.False(chip.Active);
        Assert.Equal(0x0a, chip.Read(1));
    }
    [Fact]
    public void InvalidNumericStateIsRejectedBeforeAnyMutationOrNotification()
    {
        var chip = new Intel8271();
        var state = chip.CaptureState();
        string before = JsonSerializer.Serialize(state);
        int notifications = 0;
        chip.DriveSignalsChanged += () => notifications++;
        chip.NmiChanged = _ => notifications++;
        chip.WriteDataChanged += _ => notifications++;
        Intel8271State[] invalid =
        [
            state with { Drive = -1 }, state with { Drive = 2 },
            state with { ParameterCount = -1 }, state with { ParameterCount = 6 },
            state with { RequiredParameters = -2 }, state with { RequiredParameters = 6 },
            state with { InputClockCount = -1 }, state with { MechanicalSpeedPercent = -1 },
            state with { Offset = -1 }, state with { SerialPayloadOffset = -1 },
            state with { SerialFieldOffset = -1 }, state with { WriteFieldOffset = -1 },
            state with { WriteHalfBit = -1 }, state with { WriteHalfBit = 17 },
            state with { WriteHalfDelay = -1 }, state with { WriteFraction = -1 },
            state with { SerialFraction = -1 }, state with { ReadPulseGap = -1 },
            state with { RegisterClockFraction = -1 }, state with { StepTicks = -1 },
            state with { SettleTicks = -1 }, state with { LoadTicks = -1 },
            state with { WritePulseAge = -2 }, state with { DataRequest = true },
            state with { PhysicalTracks = [-1, 0] }, state with { PhysicalTracks = [0, 256] }
        ];
        foreach (var candidate in invalid)
        {
            Assert.Throws<ArgumentException>(() => chip.RestoreState(candidate));
            Assert.Equal(before, JsonSerializer.Serialize(chip.CaptureState()));
            Assert.Equal(0, notifications);
        }
        chip.RestoreState(state);
        Assert.Equal(before, JsonSerializer.Serialize(chip.CaptureState()));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FmTransfersResumeWithTheSameRequestsBitsAndDeadlines(bool writing)
    {
        var inputs = BuildInputs(writing);
        foreach (var instant in new[] { 0, 1, 37, 1023, 4097, 7001 })
        {
            var trace = new List<string>();
            var chip = Create(trace);
            Command(chip, writing ? (byte)0x4a : (byte)0x52, 0, 1);
            for (var tick = 0; tick < instant; tick++) Advance(chip, inputs[tick], writing, trace);
            var state = JsonSerializer.Deserialize<Intel8271State>(Serialize(chip))!;
            var restoredTrace = new List<string>();
            var restored = Create(restoredTrace);
            restoredTrace.Clear();
            restored.RestoreState(state);
            Assert.Empty(restoredTrace);
            trace.Clear();
            for (var tick = instant; tick < inputs.Count; tick++)
            {
                Advance(chip, inputs[tick], writing, trace);
                Advance(restored, inputs[tick], writing, restoredTrace);
                Assert.Equal(chip.Read(0), restored.Read(0));
                Assert.Equal(chip.Drq, restored.Drq);
                Assert.Equal(chip.NextClockEvent, restored.NextClockEvent);
                Assert.Equal(chip.DriveControl, restored.DriveControl);
                Assert.Equal(chip.WriteData, restored.WriteData);
            }
            Assert.False(chip.Active);
            Assert.Equal(128L, writing ? chip.WrittenBytes(0) : chip.ReadBytes(0));
            Assert.Equal(trace, restoredTrace);
            Assert.Equal(Serialize(chip), Serialize(restored));
            Assert.Equal(0, chip.Read(1));
            Assert.Equal(0, restored.Read(1));
        }
    }

    [Fact]
    public void PendingBusCommandAndSelectedParametersResumeWithoutAcknowledgement()
    {
        var chip = Create([]);
        chip.WriteBus(true, false, 0, 0x3d);
        chip.WriteBus(true, false, 1, 0x17);
        var state = chip.CaptureState();
        var restored = Create([]);
        restored.RestoreState(state);
        for (var tick = 0; tick < 8; tick++)
        {
            chip.Tick();
            restored.Tick();
            Assert.Equal(Serialize(chip), Serialize(restored));
        }
        Assert.Equal(chip.Read(1), restored.Read(1));
        var expected = Serialize(chip);
        Assert.Throws<ArgumentException>(() => chip.RestoreState(state with { ChipClock = 1 }));
        Assert.Equal(expected, Serialize(chip));
        Assert.Throws<ArgumentException>(() => chip.RestoreState(state with { Parameters = [] }));
        Assert.Equal(expected, Serialize(chip));
    }

    private readonly record struct Input(bool ClockWindow, bool Pulse);

    private static Intel8271 Create(List<string> trace)
    {
        var chip = new Intel8271();
        chip.SetPhaseLockedSeparator(true);
        chip.SetReady(0, true);
        chip.SetTrackZero(0, true);
        chip.SetIndex(0, false);
        Command(chip, 0x35, 0x0d, 1, 0, 0x10);
        Command(chip, 0x3a, 0x17, 0);
        chip.NmiChanged = value => trace.Add($"N:{chip.InputClockCount}:{value}");
        chip.WriteDataChanged += value => trace.Add($"W:{chip.InputClockCount}:{value}");
        chip.DriveSignalsChanged += () => trace.Add($"D:{chip.InputClockCount}:{chip.DriveControl}:{chip.ActiveDrive}");
        chip.NextClockEventChanged += value => trace.Add($"T:{chip.InputClockCount}:{value}");
        return chip;
    }

    private static void Command(Intel8271 chip, byte command, params byte[] parameters)
    {
        chip.Write(0, command);
        foreach (var value in parameters) chip.Write(1, value);
        chip.Tick();
    }

    private static void Advance(Intel8271 chip, Input input, bool writing, List<string> trace)
    {
        chip.SetDataWindow(input.ClockWindow);
        if (input.Pulse)
        {
            chip.SetUnseparatedData(true);
            chip.SetUnseparatedData(false);
        }
        chip.Tick();
        if (!chip.Drq) return;
        if (writing) chip.Write(4, (byte)chip.WrittenBytes(0));
        else trace.Add($"R:{chip.InputClockCount}:{chip.Read(4)}");
    }

    private static List<Input> BuildInputs(bool writing)
    {
        var inputs = new List<Input>();
        Field(inputs, 0xfe, [0, 0, 1, 0]);
        if (writing)
        {
            for (var gap = 0; gap < 12; gap++) Byte(inputs, 0xff, 0xff);
            for (var tick = 0; tick < 22_000; tick++) inputs.Add(new(false, false));
        }
        else Field(inputs, 0xfb, Enumerable.Range(0, 128).Select(value => (byte)value).ToArray());
        return inputs;
    }

    private static void Field(List<Input> inputs, byte mark, byte[] data)
    {
        Byte(inputs, 0xff, 0xff);
        Byte(inputs, 0, 0xff); Byte(inputs, 0, 0xff);
        Byte(inputs, mark, 0xc7);
        ushort crc = 0xffff;
        foreach (var value in new[] { mark }.Concat(data))
        {
            crc ^= (ushort)(value << 8);
            for (var bit = 0; bit < 8; bit++) crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1);
        }
        foreach (var value in data) Byte(inputs, value, 0xff);
        Byte(inputs, (byte)(crc >> 8), 0xff);
        Byte(inputs, (byte)crc, 0xff);
    }

    private static void Byte(List<Input> inputs, byte data, byte clocks)
    {
        for (var bit = 7; bit >= 0; bit--)
        {
            for (var tick = 0; tick < 8; tick++) inputs.Add(new(true, tick == 0 && (clocks & 1 << bit) != 0));
            for (var tick = 0; tick < 8; tick++) inputs.Add(new(false, tick == 0 && (data & 1 << bit) != 0));
        }
    }

    private static byte[] Serialize(Intel8271 chip) => JsonSerializer.SerializeToUtf8Bytes(chip.CaptureState());
}
