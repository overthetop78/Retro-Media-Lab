using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Tests.Controllers.Intel.FDC.Chip8271;

public sealed class DriveSignalNotificationsTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WriteEdgeCallbackCannotResumeTheOldSequencer(bool rising, bool restoreWriting)
    {
        var chip = new Intel8271();
        var writing = chip.CaptureState() with
        {
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Writing,
            WriteData = !rising, WriteWord = 0x8000, WriteHalfBit = 0,
            WriteHalfDelay = 0, WritePulseAge = 0
        };
        chip.RestoreState(writing);
        bool called = false;
        int expectedHalfBit = -1;
        Action<bool> onWrite = high =>
        {
            if (called || high != rising) return;
            called = true;
            chip.SetReset(true);
            if (restoreWriting) chip.RestoreState(writing);
            expectedHalfBit = chip.CaptureState().WriteHalfBit;
        };
        try
        {
            chip.WriteDataChanged += onWrite;
            typeof(Intel8271).GetMethod("TickSerialWrite", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(chip, null);
            Assert.True(called);
            Assert.Equal(expectedHalfBit, chip.CaptureState().WriteHalfBit);
            Assert.Equal(restoreWriting, chip.CaptureState().SerialPhase == writing.SerialPhase);
        }
        finally { chip.WriteDataChanged -= onWrite; chip.SetReset(true); }
    }

    [Fact]
    public void SerialRequestRejectsTheOldGenerationAfterNmiRestoresAnActiveSequencer()
    {
        var chip = new Intel8271();
        var active = chip.CaptureState() with
        {
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Writing,
            Mode = C.NonDmaMode
        };
        chip.RestoreState(active);
        bool called = false;
        chip.NmiChanged = high =>
        {
            if (!high || called) return;
            called = true;
            chip.SetReset(true);
            chip.RestoreState(active);
        };
        try
        {
            var accepted = (bool)typeof(Intel8271).GetMethod("SerialRequest", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(chip, new object[] { (byte)0x5a })!;
            Assert.True(called);
            Assert.False(accepted);
            Assert.False(chip.CaptureState().AwaitingData);
        }
        finally { chip.NmiChanged = null; chip.SetReset(true); }
    }

    [Fact]
    public void CompletionCallbackSeesFinalStateAndCanStartTheNextSeek()
    {
        var chip = new Intel8271();
        chip.SetReady(0, true); chip.SetTrackZero(0, false);
        int completed = 0;
        chip.NmiChanged = high =>
        {
            if (!high) return;
            completed++;
            Assert.False(chip.Active); Assert.False(chip.Drq);
            Assert.Equal(RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Inactive, chip.CaptureState().SerialPhase);
            chip.Write(0, 0x69); chip.Write(1, 1);
        };
        chip.Write(0, 0x7f);
        Assert.Equal(1, completed);
        Assert.True(chip.Active);
        Assert.Equal((byte)C.Seek, chip.CaptureState().Command);
        Assert.True(chip.CaptureState().Delay > 0);
    }

    [Fact]
    public void SelectionAndStepArePublishedForTheNewDriveOnly()
    {
        var chip = new Intel8271();
        int notifications = 0;
        chip.DriveSignalsChanged += () =>
        {
            notifications++;
            Assert.Equal(1, chip.ActiveDrive);
            Assert.Equal(0, chip.SeekSteps(0)); Assert.Equal(1, chip.SeekSteps(1));
        };
        chip.Write(0, C.WriteSpecial); chip.Write(1, C.DriveOutput);
        chip.Write(1, (byte)(C.Drive1Select | C.OutputDirection | C.OutputStep));
        Assert.Equal(1, notifications);
        Assert.Equal(new[] { 0, 1 }, chip.CaptureState().PhysicalTracks);
    }

    [Fact]
    public void ANewFormatStartedInsideAnInterruptCallbackDoesNotLoseFmEdges()
    {
        var expected = new List<(long, bool)>(); var actual = new List<(long, bool)>();
        var reference = Ready(); var reentrant = Ready();
        reference.WriteDataChanged += high => expected.Add((reference.InputClockCount, high));
        reentrant.WriteDataChanged += high => actual.Add((reentrant.InputClockCount, high));
        Format(reference);
        bool started = false;
        reentrant.NmiChanged = high => { if (!high || started) return; started = true; Format(reentrant); };
        reentrant.Write(0, 0x7f);
        Assert.True(expected.Count > 10);
        Assert.Equal(expected, actual);
        reference.SetReset(true); reentrant.SetReset(true);

        static Intel8271 Ready()
        {
            var chip = new Intel8271(); chip.SetReady(0, true); chip.SetTrackZero(0, true); chip.SetIndex(0, false); return chip;
        }
        static void Format(Intel8271 chip)
        {
            chip.Write(0, C.Specify); foreach (byte value in new byte[] { 0x0d, 1, 0, 0x10 }) chip.Write(1, value);
            chip.Write(0, 0x63); foreach (byte value in new byte[] { 0, 1, 1, 0, 1 }) chip.Write(1, value);
            chip.Tick(); chip.SetIndex(0, true); chip.SetIndex(0, false);
            for (int tick = 0; tick < 128; tick++) chip.Tick();
        }
    }
    [Fact]
    public void StableIdleDoesNotNotifyAndAllObservedStateChangesDo()
    {
        var chip = new Intel8271 { MechanicalSpeedPercent = 0 };
        var notifications = 0;
        chip.DriveSignalsChanged += () => notifications++;
        for (var tick = 0; tick < 10_000; tick++) chip.Tick();
        Assert.Equal(0, notifications);
        for (var command = 0; command <= byte.MaxValue; command++)
        {
            Check(chip.Reset);
            Check(() => chip.SetReady(0, true));
            Check(() => chip.SetReady(1, true));
            Check(() => chip.SetTrackZero(0, false));
            Check(() => chip.SetTrackZero(1, false));
            Check(() => chip.Write(0, (byte)command));
            foreach (var parameter in new byte[] { 3, 0, 0x21, 16, 16 }) Check(() => chip.Write(1, parameter));
            for (var tick = 0; tick < 256; tick++)
            {
                Check(chip.Tick);
                if (tick % 17 == 0) Check(() => chip.SetIndex(chip.ActiveDrive, true));
                if (tick % 17 == 1) Check(() => chip.SetIndex(chip.ActiveDrive, false));
                if (tick % 13 == 0) Check(() => chip.SetCount(true));
                if (tick % 13 == 1) Check(() => chip.SetCount(false));
                if (tick % 7 == 0) Check(() => chip.Write(4, (byte)tick));
                if (tick % 11 == 0) Check(() => chip.Read(4));
            }
            Check(() => chip.SetReady(chip.ActiveDrive, false));
            Check(() => chip.SetWriteFault(chip.ActiveDrive, true));
            Check(() => chip.SetReset(true));
            Check(() => chip.SetReset(false));
        }
        for (var control = 0; control <= byte.MaxValue; control++)
        {
            Check(chip.Reset);
            Check(() => chip.Write(0, C.WriteSpecial));
            Check(() => chip.Write(1, C.DriveOutput));
            Check(() => chip.Write(1, (byte)control));
        }
        Assert.True(notifications > 100);

        void Check(Action action)
        {
            var before = (chip.DriveControl, chip.ActiveDrive, chip.Reading, chip.Writing);
            var count = notifications;
            action();
            var after = (chip.DriveControl, chip.ActiveDrive, chip.Reading, chip.Writing);
            if (before != after) Assert.True(notifications > count);
        }
    }
}
