using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
    [Theory]
    [InlineData(0, 1, 1, true, 0)]
    [InlineData(0, 1, 65535, true, 65534)]
    [InlineData(0, 0, 0, true, 65535)]
    [InlineData(1, 32, 4, true, 31)]
    [InlineData(2, 65535, 0, false, 12345)]
    [InlineData(0, 4660, 17185, false, 57005)]
    public void CoalescedTimerMatchesMaterializedOriginalAndRearms(int select, int compareA, int compareB, bool clear, int counter)
    {
        Sh7095? a = null, b = null;
        try
        {
            a = new Sh7095(new Bus()); b = new Sh7095(new Bus());
            foreach (var c in new[] { a, b })
            {
                c.Write8(0xfffffe16, (byte)select); c.Write8(0xfffffe60, 3); c.Write8(0xfffffe66, 0x56); c.Write8(0xfffffe10, 0x0e);
                c.Write8(0xfffffe17, 0xe0); c.Write16(0xfffffe14, (ushort)compareA);
                c.Write8(0xfffffe17, 0xf0); c.Write16(0xfffffe14, (ushort)compareB); c.Write8(0xfffffe17, 0xe0);
                c.Write8(0xfffffe11, 0); c.AdvanceCycles(65536 * (select == 0 ? 8 : select == 1 ? 32 : 128));
                Assert.Equal(0x0e, c.Read8(0xfffffe11) & 0x0e);
                c.Write8(0xfffffe11, (byte)(clear ? 0x0f : 0x0e)); c.Write16(0xfffffe12, (ushort)counter);
            }
            b.UseCoalescedLatchedTimerEvents = true;
            byte[] expected = new byte[Sh7095.ContextSize], actual = new byte[expected.Length];
            foreach (int clocks in new[] { 1, 7, 8, 31, 127, 1024, 65537, 1000000 })
            {
                a.AdvanceCycles(clocks); b.AdvanceCycles(clocks);
                a.SaveContext(expected); b.SaveContext(actual); Assert.Equal(expected, actual);
            }
            foreach (byte flags in new byte[] { 1, 3, 5, 9, 0x0f })
            {
                a.Write8(0xfffffe11, flags); b.Write8(0xfffffe11, flags);
                foreach (int clocks in new[] { 1, 8, 64, 65536 })
                {
                    a.AdvanceCycles(clocks); b.AdvanceCycles(clocks);
                    Assert.Equal(a.Read8(0xfffffe11), b.Read8(0xfffffe11)); Assert.Equal(a.Read16(0xfffffe12), b.Read16(0xfffffe12));
                    a.SaveContext(expected); b.SaveContext(actual); Assert.Equal(expected, actual);
                }
            }
            b.LoadContext(actual); b.SaveContext(actual); Assert.Equal(expected, actual);
            b.UseCoalescedLatchedTimerEvents = false; b.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { try { b?.Cpu.ClearCodeCache(); } finally { a?.Cpu.ClearCodeCache(); } }
    }

    [Fact]
    public void LatchedClearOnOneStopsEightClockWakeupsUntilFlagsAreCleared()
    {
        var c = new Sh7095(new Bus());
        try
        {
            c.Write8(0xfffffe17, 0xe0); c.Write16(0xfffffe14, 1);
            c.Write8(0xfffffe17, 0xf0); c.Write16(0xfffffe14, 1); c.Write8(0xfffffe17, 0xe0);
            c.Write16(0xfffffe12, 0xffff); c.Write8(0xfffffe11, 1); c.AdvanceCycles(8); c.AdvanceCycles(8);
            Assert.Equal(0x0f, c.Read8(0xfffffe11));
            Assert.Equal(c.Ticks + 8, new Sh7095.CpuBus(c).NextEventCycle);
            c.UseCoalescedLatchedTimerEvents = true;
            Assert.Equal(c.Ticks + 65536 * 8UL, new Sh7095.CpuBus(c).NextEventCycle);
            c.AdvanceCycles(100000); Assert.Equal(0, c.Read16(0xfffffe12));
            c.Write8(0xfffffe11, 1); Assert.Equal(c.Ticks + 8, new Sh7095.CpuBus(c).NextEventCycle);
            c.AdvanceCycles(7); Assert.Equal(1, c.Read8(0xfffffe11)); c.AdvanceCycles(1);
            Assert.Equal(0x0d, c.Read8(0xfffffe11)); // Compare A/B rearmed; overflow stays clear.
        }
        finally { c.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x88, 0x08, 0x52, 3)]
    [InlineData(0x0a, 0x02, 0x53, 3)]
    [InlineData(0x8e, 0x8e, 0x51, 3)]
    [InlineData(0x80, 0x08, 0, 0)]
    public void FrtVectorUsesOnlyEnabledPendingSources(byte status, byte enabled, int vector, int level)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            io[0x11] = status;
            chip.Write8(0xfffffe66, 0x51);
            chip.Write8(0xfffffe67, 0x52);
            chip.Write8(0xfffffe68, 0x53);
            chip.Write8(0xfffffe60, 3);
            chip.Write8(0xfffffe10, enabled);
            Assert.Equal(level, (int)chip.Cpu.GetType().BaseType!.GetField("_irqLevel", flags)!.GetValue(chip.Cpu)!);
            Assert.Equal(vector, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }
    [Fact]
    public void TimerPinsCountCaptureAndPublishCompareLevels()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            var edges = new List<string>();
            chip.TimerOutputAChanged = level => edges.Add("A" + level);
            chip.TimerOutputBChanged = level => edges.Add("B" + level);
            chip.Write16(0xfffffe14, 2);
            chip.Write8(0xfffffe17, 0x10); chip.Write16(0xfffffe14, 3);
            chip.Write8(0xfffffe17, 3); chip.Write8(0xfffffe16, 3);
            for (int n = 0; n < 3; n++)
            {
                chip.SetTimerClockInput(true); chip.SetTimerClockInput(true);
                chip.AdvanceCycles(6); chip.SetTimerClockInput(false); chip.AdvanceCycles(6);
            }
            Assert.Equal(3, chip.Read16(0xfffffe12)); Assert.Equal(new[] { "ATrue", "BTrue" }, edges);
            chip.SetTimerCaptureInput(true); Assert.Equal(0, chip.Read16(0xfffffe18));
            chip.SetTimerCaptureInput(false); Assert.Equal(3, chip.Read16(0xfffffe18));
            chip.Write8(0xfffffe16, 0x83); chip.SetTimerClockInput(true);
            chip.SetTimerCaptureInput(true); Assert.Equal(4, chip.Read16(0xfffffe18));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            chip.Reset(); chip.LoadContext(state);
            chip.SetTimerClockInput(true); Assert.Equal(4, chip.Read16(0xfffffe12));
            Assert.True(chip.TimerOutputA); Assert.True(chip.TimerOutputB);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0, 2)] [InlineData(1, 64)] [InlineData(2, 128)] [InlineData(3, 256)]
    [InlineData(4, 512)] [InlineData(5, 1024)] [InlineData(6, 4096)] [InlineData(7, 8192)]
    public void WatchdogPinUsesSelectedClockAndRestoresThe128CyclePulse(int select, int divisor)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            var edges = new List<(ulong, bool)>();
            chip.WatchdogOverflowChanged = active => edges.Add((chip.Ticks, active));
            chip.Write16(0xfffffe80, (ushort)(0xa560 | select)); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(divisor - 1); Assert.False(chip.WatchdogOverflowActive);
            chip.AdvanceCycles(1); Assert.True(chip.WatchdogOverflowActive);
            Assert.Equal(0, chip.Read8(0xfffffe80) & 0x80);
            chip.AdvanceCycles(64); byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            chip.AdvanceCycles(64); Assert.False(chip.WatchdogOverflowActive);
            Assert.Equal(new[] { ((ulong)divisor, true), ((ulong)divisor + 128, false) }, edges);
            chip.LoadContext(state); chip.AdvanceCycles(63); Assert.True(chip.WatchdogOverflowActive);
            chip.AdvanceCycles(1); Assert.False(chip.WatchdogOverflowActive);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ResetFromWatchdogPinDoesNotAdvanceTheOldExecutionSlice()
    {
        var chip = new Sh7095(new Bus()); var reset = new Sh7095(new Bus());
        try
        {
            chip.WatchdogOverflowChanged = active => { if (active) chip.Reset(); };
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(1000);
            byte[] actual = new byte[Sh7095.ContextSize], expected = new byte[actual.Length];
            chip.SaveContext(actual); reset.SaveContext(expected); Assert.Equal(expected, actual);
        }
        finally { try { chip.Cpu.ClearCodeCache(); } finally { reset.Cpu.ClearCodeCache(); } }
    }
    [Fact]
    public void WatchdogOverflowResetsItsCounterAndKeepsThe128ClockPulse()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            var edges = new List<(ulong, bool)>();
            chip.WatchdogOverflowChanged = active => edges.Add((chip.Ticks, active));
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(1000);
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            Assert.Equal(0, chip.Read8(0xfffffe81));
            Assert.Equal(new[] { (2ul, true), (130ul, false) }, edges);
            Assert.Equal(0x9f, chip.Read8(0xfffffe83));
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.Equal(0, (int)typeof(Sh7095).GetField("_wdtRemainder", flags)!.GetValue(chip)!);
        }
        finally { chip.WatchdogOverflowChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void WatchdogResetStatusUsesProtectedWordWritesAndSavedReadAcknowledgement()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            Assert.Equal(0x1f, chip.Read8(0xfffffe83));
            chip.Write8(0xfffffe83, 0xff); chip.Write32(0xfffffe82, 0x5a600000); chip.Write16(0xfffffe82, 0x1260);
            Assert.Equal(0x1f, chip.Read8(0xfffffe83));
            chip.Write16(0xfffffe82, 0x5a60); Assert.Equal(0x7f, chip.Read8(0xfffffe83));
            chip.Write16(0xfffffe82, 0x5a00);
            chip.Write32(0xfffffe80, 0xa5605aff); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(0x9f, state[140 + 0x83]);
            chip.Write16(0xfffffe82, 0xa500); chip.SaveContext(state);
            Assert.Equal(0x9f, state[140 + 0x83]); // Reading another register did not acknowledge WOVF.
            Assert.Equal(0x9f, chip.Read8(0xfffffe83)); chip.SaveContext(state);
            chip.Write16(0xfffffe82, 0x5a60); Assert.Equal(0xff, chip.Read8(0xfffffe83));
            chip.Write16(0xfffffe82, 0xa501); Assert.Equal(0xff, chip.Read8(0xfffffe83));
            chip.Write16(0xfffffe82, 0xa500); Assert.Equal(0x7f, chip.Read8(0xfffffe83));
            chip.LoadContext(state); chip.Write16(0xfffffe82, 0xa500); Assert.Equal(0x1f, chip.Read8(0xfffffe83));
            chip.Reset(true); Assert.Equal(0x1f, chip.Read8(0xfffffe83));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void IntervalOverflowDoesNotSetWatchdogResetStatus()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write16(0xfffffe80, 0xa520); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            Assert.Equal(0x80, chip.Read8(0xfffffe80) & 0x80);
            Assert.Equal(0x1f, chip.Read8(0xfffffe83));
            Assert.False(chip.WatchdogOverflowActive);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

}
