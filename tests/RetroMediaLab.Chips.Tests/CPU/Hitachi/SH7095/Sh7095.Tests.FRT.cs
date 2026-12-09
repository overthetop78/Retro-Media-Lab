using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void TimerPrescalerChangeClearsOnlyTheClockSelectionPhase(int select)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe16, 2); chip.AdvanceCycles(100);
            chip.Write8(0xfffffe16, (byte)(0x80 | select));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            Assert.Equal(select == 2 ? 100 : 0, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(6100)));
            chip.LoadContext(state);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0, 7, 11, 9, 65536)]
    [InlineData(6, 7, 5, 11, 6)]
    [InlineData(65534, 7, 11, 13, 2)]
    [InlineData(0, 0, 11, 9, 11)]
    [InlineData(7, 7, 0, 9, 65529)]
    public void ClearOnCompareSchedulesOnlyReachableObservableEvents(int counter, int compareA, int compareB, byte flags, int steps)
    {
        var plain = new Sh7095(new Bus()) { UseCoalescedLatchedTimerEvents = false };
        var grouped = new Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { plain, grouped })
            {
                chip.Write8(0xfffffe17, 0xe0); chip.Write16(0xfffffe14, (ushort)compareA);
                chip.Write8(0xfffffe17, 0xf0); chip.Write16(0xfffffe14, (ushort)compareB);
                chip.Write8(0xfffffe17, 0xe0); chip.AdvanceCycles(65536 * 8);
                Assert.Equal(0x0e, chip.Read8(0xfffffe11) & 0x0e);
                chip.Write8(0xfffffe11, flags); chip.Write16(0xfffffe12, (ushort)counter);
            }
            Assert.Equal(grouped.Ticks + (ulong)(steps * 8), new Sh7095.CpuBus(grouped).NextEventCycle);
            byte[] expected = new byte[Sh7095.ContextSize], actual = new byte[Sh7095.ContextSize];
            foreach (int clocks in new[] { steps * 8 - 1, 1, 13, 524289 })
            {
                plain.AdvanceCycles(clocks); grouped.AdvanceCycles(clocks);
                plain.SaveContext(expected); grouped.SaveContext(actual); Assert.Equal(expected, actual);
            }
        }
        finally { try { grouped.Cpu.ClearCodeCache(); } finally { plain.Cpu.ClearCodeCache(); } }
    }

    [Fact]
    public void DirectTimerCaptureDoesNotLatchWhileTheTimerModuleIsStopped()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write16(0xfffffe12, 0x1234); chip.Write8(0xfffffe91, 0x02);
            chip.CaptureTimerInput();
            Assert.Equal(0, chip.Read8(0xfffffe11) & 0x80); Assert.Equal(0, chip.Read16(0xfffffe18));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x02, false)] [InlineData(0x04, false)] [InlineData(0x08, false)] [InlineData(0x0e, false)]
    [InlineData(0x02, true)] [InlineData(0x04, true)] [InlineData(0x08, true)] [InlineData(0x0e, true)]
    public void IndependentlyLatchedFrtEventsPreserveOutputEdgesAndContext(byte latched, bool clear)
    {
        var plain = new Sh7095(new Bus()) { UseCoalescedLatchedTimerEvents = false };
        var grouped = new Sh7095(new Bus()) { UseCoalescedLatchedTimerEvents = false };
        var plainEdges = new List<(char, bool, ulong)>(); var groupedEdges = new List<(char, bool, ulong)>();
        try
        {
            foreach (var chip in new[] { plain, grouped })
            {
                chip.Write8(0xfffffe17, 0xe0); chip.Write16(0xfffffe14, 7);
                chip.Write8(0xfffffe17, 0xf0); chip.Write16(0xfffffe14, 11);
                chip.Write8(0xfffffe17, 0xe0); chip.AdvanceCycles(65536 * 8);
                Assert.Equal(0x0e, chip.Read8(0xfffffe11) & 0x0e);
                chip.Write8(0xfffffe11, (byte)(latched | (clear ? 1 : 0)));
                chip.Write8(0xfffffe17, 0xe3); chip.Write16(0xfffffe12, 0xfffe);
            }
            grouped.UseCoalescedLatchedTimerEvents = true;
            plain.TimerOutputAChanged = level => plainEdges.Add(('A', level, plain.Ticks));
            plain.TimerOutputBChanged = level => plainEdges.Add(('B', level, plain.Ticks));
            grouped.TimerOutputAChanged = level => groupedEdges.Add(('A', level, grouped.Ticks));
            grouped.TimerOutputBChanged = level => groupedEdges.Add(('B', level, grouped.Ticks));
            byte[] expected = new byte[Sh7095.ContextSize], actual = new byte[Sh7095.ContextSize];
            foreach (int clocks in new[] { 7, 1, 8, 39, 1, 32, 4000, 524289 })
            {
                plain.AdvanceCycles(clocks); grouped.AdvanceCycles(clocks);
                plain.SaveContext(expected); grouped.SaveContext(actual);
                Assert.Equal(expected, actual); Assert.Equal(plainEdges, groupedEdges);
            }
        }
        finally
        {
            plain.TimerOutputAChanged = plain.TimerOutputBChanged = null;
            grouped.TimerOutputAChanged = grouped.TimerOutputBChanged = null;
            try { grouped.Cpu.ClearCodeCache(); } finally { plain.Cpu.ClearCodeCache(); }
        }
    }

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
            a.UseCoalescedLatchedTimerEvents = false; b.UseCoalescedLatchedTimerEvents = false;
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
            Assert.True(c.UseCoalescedLatchedTimerEvents);
            Assert.Equal(c.Ticks + 65536 * 8UL, new Sh7095.CpuBus(c).NextEventCycle);
            c.UseCoalescedLatchedTimerEvents = false;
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

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)]
    [InlineData(false, true)] [InlineData(true, true)]
    public void InternalWatchdogResetHoldsCpuFor512ClocksAndRestoresMidPulse(bool manual, bool native)
    {
        var bus = new WatchdogExecutionBus();
        var chip = new Sh7095(bus);
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.Write32(0xffffffec, 0xa55a0008);
            chip.Write32(0xfffffff8, 0xa55a00ff); chip.Write32(0xfffffff0, 0xa55a0010);
            chip.Write16(0xfffffe82, manual ? (ushort)0x5a60 : (ushort)0x5a40);
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            bus.VectorReads.Clear(); bus.Fetches = 0;
            chip.AdvanceCycles(2);
            Assert.True(chip.WatchdogInternalResetActive); Assert.True(chip.WatchdogOverflowActive);
            Assert.Empty(bus.VectorReads);
            Assert.Equal(127, chip.Execute(127));
            Assert.Equal(129ul, chip.Ticks); Assert.Equal(0, bus.Fetches);
            Assert.True(chip.WatchdogOverflowActive);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            Assert.Equal(514ul, System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(state.AsSpan(6208)));
            chip.Execute(1); Assert.False(chip.WatchdogOverflowActive); Assert.True(chip.WatchdogInternalResetActive);
            chip.Execute(383); Assert.True(chip.WatchdogInternalResetActive); Assert.Empty(bus.VectorReads);
            chip.Execute(1);
            Assert.Equal(514ul, chip.Ticks); Assert.False(chip.WatchdogInternalResetActive);
            Assert.Equal(manual ? new uint[] { 8, 12 } : new uint[] { 0, 4 }, bus.VectorReads);
            Assert.Equal(manual ? 0x300u : 0x100u, chip.Cpu.ProgramCounter);
            Assert.Equal(manual ? 0x4000u : 0x2000u, chip.Cpu.R[15]);
            Assert.Equal(manual ? 0xff : 0xdf, chip.Read8(0xfffffe83));
            Assert.Equal(manual ? 0x1234u : 0xaaffu, chip.Read32(0xffffffe8));
            byte[] expected = new byte[state.Length]; chip.SaveContext(expected);
            chip.LoadContext(state); bus.VectorReads.Clear(); chip.Execute(385);
            chip.Read8(0xfffffe83); chip.Read32(0xffffffe8);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual); Assert.Equal(expected, actual);
            chip.Execute(4); Assert.True(bus.Fetches > 0); Assert.True(chip.Cpu.R[0] > 0);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void WatchdogResetFromRunningCpuStopsInstructionsDuringTheHold(bool native)
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write16(0xfffffe82, 0x5a40); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            Assert.Equal(20, chip.Execute(20));
            Assert.Equal(20ul, chip.Ticks); Assert.Equal(20ul, chip.Cpu.Cycles);
            Assert.True(chip.WatchdogInternalResetActive);
            Assert.InRange(chip.Cpu.R[0], 0u, 2u);
            chip.Execute(494);
            Assert.False(chip.WatchdogInternalResetActive); Assert.Equal(0x100u, chip.Cpu.ProgramCounter);
            Assert.Equal(0u, chip.Cpu.R[0]); Assert.Equal(514ul, chip.Cpu.Cycles);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ExternalResetCancelsAnInternalWatchdogReset(bool manual)
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.Write16(0xfffffe82, 0x5a40); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(20); Assert.True(chip.WatchdogInternalResetActive);
            chip.Reset(manual ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);
            Assert.False(chip.WatchdogInternalResetActive); Assert.False(chip.WatchdogOverflowActive);
            Assert.Equal(0x1f, chip.Read8(0xfffffe83));
            Assert.Equal(manual ? 20ul : 0ul, chip.Ticks);
            Assert.Equal(manual ? 0x300u : 0x100u, chip.Cpu.ProgramCounter);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    public static IEnumerable<object[]> WatchdogClockPairs()
    {
        int[] divisors = [2, 64, 128, 256, 512, 1024, 4096, 8192];
        for (int previous = 0; previous < 8; previous++)
            for (int next = 0; next < 8; next++)
                yield return new object[] { previous, next, divisors[previous], divisors[next] };
    }

    [Theory]
    [MemberData(nameof(WatchdogClockPairs))]
    public void WatchdogClockChangesWhileStoppedResetOnlyAChangedDivider(int previous, int next, int oldDivisor, int newDivisor)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write16(0xfffffe80, (ushort)(0xa520 | previous)); chip.Write16(0xfffffe80, 0x5a05);
            chip.AdvanceCycles(oldDivisor - 1);
            Assert.Equal(5, chip.Read8(0xfffffe81));
            chip.Write16(0xfffffe80, (ushort)(0xa500 | previous)); // Manual 12.4.2: stop TME before selecting a different clock.
            chip.Write16(0xfffffe80, (ushort)(0xa500 | next));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(previous == next ? oldDivisor - 1 : 0,
                System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(6104)));
            Assert.Equal(5, chip.Read8(0xfffffe81)); Assert.True(Sh7095.CanLoadContext(state));
            chip.Write16(0xfffffe80, (ushort)(0xa520 | next));
            if (previous != next) { chip.AdvanceCycles(newDivisor - 1); Assert.Equal(5, chip.Read8(0xfffffe81)); }
            chip.AdvanceCycles(1); Assert.Equal(6, chip.Read8(0xfffffe81));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void InternalWatchdogResetPreservesExternallyDrivenIrqAndDreq(bool manual)
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.SetExternalInterrupt(4, 0x55); chip.SetDreq(1, true);
            chip.Write16(0xfffffe82, manual ? (ushort)0x5a60 : (ushort)0x5a40);
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(2); Assert.True(chip.Dreq[1]);
            chip.Execute(512); Assert.True(chip.Dreq[1]);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(4u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(state.AsSpan(116)));
            Assert.Equal(0x55u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(state.AsSpan(120)));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Fact]
    public void WatchdogCallbackObservesBothResetSignalsAlreadyCommitted()
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            int assertions = 0;
            chip.WatchdogOverflowChanged = active =>
            {
                if (!active) return;
                assertions++;
                Assert.True(chip.WatchdogInternalResetActive);
                chip.Write16(0xfffffe82, 0x5a00); // CPU-owned register writes do not execute while reset is asserted.
                Assert.Equal(0xdf, chip.Read8(0xfffffe83));
            };
            chip.Write16(0xfffffe82, 0x5a40); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(2); Assert.Equal(1, assertions);
            chip.Execute(512); Assert.Equal(0x100u, chip.Cpu.ProgramCounter);
        }
        finally { chip.WatchdogOverflowChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Fact]
    public void ManualWatchdogResetStopsRefreshCountingAndRestoresItsPreservedPhase()
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.Write32(0xffffffec, 0xa55a0008);
            chip.Write32(0xfffffff8, 0xa55a0003); chip.Write32(0xfffffff4, 0xa55a0001);
            chip.Write32(0xfffffff0, 0xa55a0010); chip.AdvanceCycles(3);
            chip.Write16(0xfffffe82, 0x5a60); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(2); Assert.True(chip.WatchdogInternalResetActive);
            chip.Execute(256);
            Assert.Equal(1u, chip.Read32(0xfffffff4));
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80); Assert.False(chip.RefreshPending);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(5, state[6204]);
            chip.Execute(256); Assert.False(chip.WatchdogInternalResetActive);
            Assert.Equal(1u, chip.Read32(0xfffffff4));
            chip.Execute(10); Assert.Equal(1u, chip.Read32(0xfffffff4));
            chip.Execute(1); Assert.Equal(2u, chip.Read32(0xfffffff4));
            byte[] expected = new byte[state.Length]; chip.SaveContext(expected);
            chip.LoadContext(state); chip.Execute(267);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0, false, false)] [InlineData(1, false, false)] [InlineData(2, false, false)]
    [InlineData(0, true, false)] [InlineData(1, true, false)] [InlineData(2, true, false)]
    [InlineData(0, false, true)] [InlineData(1, false, true)] [InlineData(2, false, true)]
    [InlineData(0, true, true)] [InlineData(1, true, true)] [InlineData(2, true, true)]
    public void ExecuteStopsOnExternalResetOrRestoreWithoutChangingTheNewState(int change, bool native, bool idle)
    {
        var bus = new WatchdogExecutionBus();
        var chip = new Sh7095(bus); var reference = new Sh7095(new WatchdogExecutionBus());
        try
        {
            reference.AdvanceCycles(7); reference.Cpu.Reset(false, reference.Ticks); reference.Cpu.R[3] = 0x1234;
            byte[] expected = new byte[Sh7095.ContextSize]; reference.SaveContext(expected);
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.AdvanceCycles(17); chip.Cpu.Reset(false, chip.Ticks); chip.Cpu.R[1] = 0xabcd;
            if (idle)
            {
                chip.Write16(0xfffffe82, 0x5a60); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
                chip.AdvanceCycles(2);
            }
            bool changed = false;
            bus.ClockAction = () =>
            {
                bus.ClockAction = null; changed = true;
                if (change == 2) { chip.LoadContext(expected); return; }
                byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
                reference.LoadContext(before); reference.Reset(change == 1); reference.SaveContext(expected);
                chip.Reset(change == 1);
            };
            int executed = chip.Execute(idle ? 512 : 20);
            Assert.True(changed); Assert.Equal(idle ? 128 : 20, executed);
            byte[] actual = new byte[expected.Length]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.ClockAction = null; try { chip.Cpu.ClearCodeCache(); } finally { reference.Cpu.ClearCodeCache(); } }
    }


    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void RestoreDuringCpuReadDoesNotCommitTheOldReadModifyWrite(bool native)
    {
        var bus = new WatchdogExecutionBus { Opcode = 0x411b }; // TAS.B @R1.
        var chip = new Sh7095(bus); var reference = new Sh7095(new WatchdogExecutionBus());
        try
        {
            byte[] expected = new byte[Sh7095.ContextSize]; reference.SaveContext(expected);
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Cpu.R[1] = 0x400;
            bool restored = false;
            bus.DataReadAction = () => { bus.DataReadAction = null; restored = true; chip.LoadContext(expected); };
            Assert.InRange(chip.Execute(20), 1, 20);
            Assert.True(restored); Assert.Equal(0, bus.DataWrites);
            byte[] actual = new byte[expected.Length]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.DataReadAction = null; try { chip.Cpu.ClearCodeCache(); } finally { reference.Cpu.ClearCodeCache(); } }
    }

    private sealed class WatchdogExecutionBus : ISh2Bus
    {
        public int Fetches, AdvanceCalls, DataWrites;
        public Action? DataReadAction;
        public ushort Opcode = 0x7001;
        public Action? ClockAction;
        public void AdvanceCycles(int cycles) { AdvanceCalls++; ClockAction?.Invoke(); }
        public List<uint> VectorReads = [];
        public byte Read8(uint address) { if (address == 0x400) { DataReadAction?.Invoke(); return 0x12; } return 0; }
        public ushort Read16(uint address) { Fetches++; return Opcode; } // ADD #1,R0: visible only when the CPU runs.
        public uint Read32(uint address)
        {
            if (address < 16) VectorReads.Add(address);
            return address switch { 0 => 0x100, 4 => 0x2000, 8 => 0x300, 12 => 0x4000, _ => 0 };
        }
        public void Write8(uint address, byte value) => DataWrites++;
        public void Write16(uint address, ushort value) { }
        public void Write32(uint address, uint value) { }
    }

}
