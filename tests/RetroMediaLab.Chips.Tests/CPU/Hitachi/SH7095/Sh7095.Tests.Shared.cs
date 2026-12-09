using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void TimedAccessKeepsInternalCacheAndExternalAreaBoundaries(bool physical, bool untimedRam)
    {
        var host = new PhysicalTestBus(4) { RamHint = untimedRam };
        var chip = physical ? new Sh7095(host, false) : new Sh7095(new CacheTimingBus { Ram = untimedRam });
        try
        {
            var bus = new Sh7095.CpuBus(chip);
            foreach (uint address in new uint[] { 0xc0000000, 0xdfffffff }) Assert.False(bus.IsTimedAccess(address));
            foreach (uint address in new uint[] { 0x40000000, 0x5fffffff, 0x60000000, 0x7fffffff, 0x80000000, 0x9fffffff, 0xa0000000, 0xbfffffff, 0xe0000000, 0xffffffff })
                Assert.True(bus.IsTimedAccess(address));
            foreach (uint address in new uint[] { 0, 0x07ffffff, 0x20000000, 0x27ffffff })
                Assert.Equal(physical || !untimedRam, bus.IsTimedAccess(address));
            foreach (uint address in new uint[] { 0x08000000, 0x1fffffff, 0x28000000, 0x3fffffff })
                Assert.Equal(!untimedRam, bus.IsTimedAccess(address));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(Sh7095ClockMode.ExternalSynchronized, true, 0)]
    [InlineData(Sh7095ClockMode.ExternalPhaseShifted, true, 90)]
    [InlineData(Sh7095ClockMode.ExternalDirect, false, 0)]
    public void ClockModeIsFixedByTheInitialModePins(Sh7095ClockMode mode, bool pll, int phase)
    {
        var chip = new Sh7095(new Bus(), null, mode);
        try
        {
            Assert.Equal(mode, chip.ClockMode); Assert.Equal(pll, chip.PllEnabled); Assert.Equal(phase, chip.ClockPhaseDegrees);
            chip.Reset(true); Assert.Equal(mode, chip.ClockMode); Assert.Equal(Sh7095ClockState.Running, chip.ClockState);
            Assert.Throws<ArgumentOutOfRangeException>(() => new Sh7095(new Bus(), null, (Sh7095ClockMode)0));
            Assert.Throws<ArgumentOutOfRangeException>(() => chip.AdvanceClockInput(-1));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void ClockPauseUsesStandbyAndNmiWithoutSyntheticRestoreEdges(bool native, bool rising)
    {
        var chip = new Sh7095(new WatchdogExecutionBus { Opcode = 0x001b }, null, Sh7095ClockMode.ExternalSynchronized);
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write16(0xfffffe80, 0xa500); // WDT off, CKS=0: 512 stabilization clocks.
            if (rising) { chip.Write16(0xfffffee0, 0x100); chip.SetNmiInput(false); }
            chip.Write32(0xfffffff8, 0xa55a0007); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.Write8(0xfffffe91, 0x80); Assert.Equal(3, chip.AdvanceClockInput(3));
            chip.AdvanceCycles(2); // Past the documented five entry clocks.
            var edges = new List<bool>(); chip.ClockPauseAcknowledgeChanged = high =>
            {
                edges.Add(high);
                if (high)
                {
                    Assert.Equal(Sh7095PowerState.Running, chip.PowerState);
                    Assert.True(new Sh7095.CpuBus(chip).NextEventCycle > chip.Ticks);
                }
            };
            chip.SetClockPauseRequest(false); Assert.False(chip.ClockPauseAcknowledge); Assert.Equal(Sh7095ClockState.Paused, chip.ClockState);
            Assert.Equal(new[] { false }, edges);
            uint pc = chip.Cpu.ProgramCounter, refresh = chip.Read32(0xfffffff4); ulong at = chip.Ticks;
            Assert.Equal(0, chip.AdvanceClockInput(0)); Assert.Equal(at, chip.Ticks);
            chip.AdvanceClockInput(100); Assert.Equal(pc, chip.Cpu.ProgramCounter); Assert.Equal(refresh, chip.Read32(0xfffffff4));
            byte[] paused = new byte[Sh7095.ContextSize]; chip.SaveContext(paused); Assert.True(Sh7095.CanLoadContext(paused));
            chip.SetClockPauseRequest(true); Assert.False(chip.ClockPauseAcknowledge); // CKPREQ alone does not wake the clock.
            chip.LoadContext(paused); Assert.Single(edges);
            chip.SetNmiInput(rising); Assert.Equal(Sh7095ClockState.Stabilizing, chip.ClockState); Assert.False(chip.ClockPauseAcknowledge);
            chip.AdvanceCycles(100); byte[] mid = new byte[Sh7095.ContextSize]; chip.SaveContext(mid); Assert.True(Sh7095.CanLoadContext(mid));
            chip.AdvanceCycles(411); Assert.False(chip.ClockPauseAcknowledge); chip.AdvanceCycles(1);
            Assert.True(chip.ClockPauseAcknowledge); Assert.Equal(Sh7095ClockState.Running, chip.ClockState); Assert.Equal(refresh, chip.Read32(0xfffffff4));
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(mid); Assert.Equal(2, edges.Count); chip.AdvanceCycles(412);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
            Assert.Equal(new[] { false, true, true }, edges);
            chip.LoadContext(paused); chip.Reset(); Assert.True(chip.ClockPauseAcknowledge); Assert.Equal(Sh7095ClockState.Running, chip.ClockState);
        }
        finally { chip.ClockPauseAcknowledgeChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ClockPauseRequiresStandbyAndDisabledWatchdog(bool standby)
    {
        var chip = new Sh7095(new WatchdogExecutionBus { Opcode = 0x001b });
        try
        {
            if (standby) { chip.Write8(0xfffffe91, 0x80); chip.Execute(3); chip.Write16(0xfffffe80, 0xa520); }
            chip.SetClockPauseRequest(false); Assert.True(chip.ClockPauseAcknowledge); Assert.Equal(Sh7095ClockState.Running, chip.ClockState);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6520, 0)] [InlineData(6521, 2)] [InlineData(6522, 3)] [InlineData(6522, 1)] [InlineData(6523, 1)]
    public void InvalidClockContextIsRejectedWithoutMutation(int offset, byte value)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone(); invalid[offset] = value;
            Assert.False(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            var after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
            invalid = (byte[])before.Clone(); invalid[6520] = 4;
            Assert.True(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(false, true)] [InlineData(true, true)]
    public void ClockAcknowledgeCallbackCanReplaceTheContext(bool restore, bool onWakeup)
    {
        var chip = new Sh7095(new WatchdogExecutionBus { Opcode = 0x001b });
        try
        {
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            chip.Write8(0xfffffe91, 0x80); chip.Execute(3); chip.AdvanceCycles(2);
            if (onWakeup) chip.SetClockPauseRequest(false);
            bool replaced = false;
            chip.ClockPauseAcknowledgeChanged = _ => { chip.ClockPauseAcknowledgeChanged = null; replaced = true; if (restore) chip.LoadContext(saved); else chip.Reset(); };
            if (onWakeup) { chip.SetNmiInput(false); chip.AdvanceCycles(512); } else chip.SetClockPauseRequest(false);
            Assert.True(replaced); Assert.Equal(Sh7095ClockState.Running, chip.ClockState);
            Assert.True(chip.ClockPauseAcknowledge); var actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual);
            Assert.True(Sh7095.CanLoadContext(actual));
        }
        finally { chip.ClockPauseAcknowledgeChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    public static IEnumerable<object[]> ReentrantSignalCases()
    {
        foreach (bool restore in new[] { false, true })
            for (int kind = 0; kind < 7; kind++)
                foreach (bool peripheral in new[] { false, true })
                    if (peripheral || kind >= 2) yield return new object[] { restore, kind, peripheral };
    }

    [Theory]
    [MemberData(nameof(ReentrantSignalCases))]
    public void SignalOperationsAbandonReplacedContexts(bool restore, int kind, bool peripheral)
    {
        var host = new WatchdogExecutionBus(); var chip = new Sh7095(host);
        var binding = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var io = (byte[])typeof(Sh7095).GetField("_io", binding)!.GetValue(chip)!;
        byte[] resetIo = (byte[])io.Clone();
        try
        {
            chip.Write8(0xfffffe02, 0x10);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            byte[] expected = restore ? (byte[])io.Clone() : resetIo;
            bool replaced = false;
            void Replace() { replaced = true; host.ClockAction = null; if (restore) chip.LoadContext(saved); else chip.Reset(); }
            if (peripheral) DeferFrtCompareAtItsMaterializationBoundary(chip, Replace);
            else
            {
                var core = chip.Cpu.GetType().BaseType!;
                core.GetField("_deferClockUpdates", binding)!.SetValue(chip.Cpu, true);
                core.GetField("_busDeadline", binding)!.SetValue(chip.Cpu, new Sh7095.CpuBus(chip).NextEventCycle);
                core.GetMethod("step", binding)!.Invoke(chip.Cpu, new object[] { 1 });
                host.ClockAction = Replace;
            }
            switch (kind)
            {
                case 0: chip.SetNmiInput(false); break;
                case 1: chip.SetDreq(0, true); break;
                case 2: chip.SetSerialReceiveInput(false); break;
                case 3: chip.SetSerialClockInput(false); break;
                case 4: chip.ReceiveSerial(0x5a); break;
                case 5: chip.SerialTransmitChanged = _ => { }; break;
                case 6: chip.SerialClockChanged = _ => { }; break;
            }
            Assert.True(replaced); Assert.Equal(expected, io);
            Assert.True(chip.SerialReceiveInput); Assert.True(chip.SerialClockInput);
            Assert.False(chip.Dreq[0]); Assert.False((bool)typeof(Sh7095).GetField("_nmiPending", binding)!.GetValue(chip)!);
            Assert.Null(chip.SerialTransmitChanged); Assert.Null(chip.SerialClockChanged);
        }
        finally { host.ClockAction = null; chip.TimerOutputAChanged = null; chip.SerialTransmitChanged = null; chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 0)] [InlineData(true, 0)] [InlineData(false, 1)] [InlineData(true, 1)]
    [InlineData(false, 2)] [InlineData(true, 2)] [InlineData(false, 3)] [InlineData(true, 3)]
    public void SpecializedRegisterReadsDoNotObserveTheReplacementContext(bool restore, int kind)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffff80, 0x1234); chip.Write32(0xfffffff0, 0xa55a0080);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            bool replaced = false;
            DeferFrtCompareAtItsMaterializationBoundary(chip, () => { replaced = true; if (restore) chip.LoadContext(saved); else chip.Reset(); });
            uint result = kind switch { 0 => chip.Read32(0xffffff80), 1 => chip.Read32(0xffffffb0), 2 => chip.Read32(0xfffffff0), _ => chip.Read16(0xfffffff2) };
            Assert.True(replaced); Assert.Equal(0u, result);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.Equal((byte)0, typeof(Sh7095).GetField("_dmaStatusRead", flags)!.GetValue(chip));
            Assert.Equal(false, typeof(Sh7095).GetField("_refreshCompareRead", flags)!.GetValue(chip));
        }
        finally { chip.TimerOutputAChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DmaModuleStandbyClearsOnlyDmeAndDoesNotReenableItOnExit()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff88, 7); chip.Write32(0xffffff8c, 0x400);
            chip.Write32(0xffffffb0, 9); chip.Write8(0xfffffe91, 0x10);
            Assert.Equal(8u, chip.Read32(0xffffffb0)); Assert.Equal(0x300u, chip.Read32(0xffffff80));
            Assert.Equal(7u, chip.Read32(0xffffff88)); Assert.Equal(0x400u, chip.Read32(0xffffff8c));
            chip.Write8(0xfffffe91, 0); Assert.Equal(8u, chip.Read32(0xffffffb0));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalBusTimingCannotBeDisabledByTheLogicalRamHint()
    {
        var host = new PhysicalTestBus(4) { RamHint = true }; var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        try
        {
            host.Beats.Clear(); // Constructor reset-vector reads precede the mapping query.
            var bus = new Sh7095.CpuBus(chip);
            Assert.True(bus.IsTimedAccess(0x300)); Assert.False(bus.IsTimedAccess(0xc0000300));
            Assert.False(bus.TryMapFetch(0x300, out _, out _, out _)); Assert.Empty(host.Beats);
            chip.Write8(0xfffffe92, 1); chip.Read32(0x300); int beats = host.Beats.Count;
            Assert.True(bus.TryMapFetch(0x300, out var map, out uint start, out _)); Assert.Equal(0x300u, start); Assert.Equal(16, map.Length);
            Assert.False(bus.TryMapFetch(0x400, out _, out _, out _)); Assert.Equal(beats, host.Beats.Count);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    private static void DeferFrtCompareAtItsMaterializationBoundary(Sh7095 chip, Action replace)
    {
        chip.Write8(0xfffffe16, 0); chip.Write8(0xfffffe17, 0xe2);
        chip.Write16(0xfffffe14, 1); chip.Write16(0xfffffe12, 0);
        chip.TimerOutputAChanged = high => { if (high) { chip.TimerOutputAChanged = null; replace(); } };
        // The valid boundary inside AdvanceCyclesCore, before SynchronizePeripherals.
        typeof(Sh7095).GetProperty(nameof(Sh7095.Ticks))!.SetValue(chip, 8UL);
    }

    [Theory]
    [InlineData(false, 0)] [InlineData(true, 0)] [InlineData(false, 1)] [InlineData(true, 1)]
    [InlineData(false, 2)] [InlineData(true, 2)] [InlineData(false, 3)] [InlineData(true, 3)]
    [InlineData(false, 4)] [InlineData(true, 4)] [InlineData(false, 5)] [InlineData(true, 5)]
    [InlineData(false, 6)] [InlineData(true, 6)] [InlineData(false, 7)] [InlineData(true, 7)]
    public void InternalWritesStopWhenTheirSynchronizationReplacesTheContext(bool restore, int kind)
    {
        var chip = new Sh7095(new Bus());
        var io = (byte[])typeof(Sh7095).GetField("_io", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(chip)!;
        byte[] resetIo = (byte[])io.Clone();
        try
        {
            chip.Write8(0xfffffe01, 0x27); chip.Write16(0xfffffe80, 0x5a07);
            chip.Write32(0xffffff80, 0x1234); chip.Write32(0xffffffe8, 0xa55a00cd);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            byte[] expected = restore ? (byte[])io.Clone() : resetIo;
            bool replaced = false;
            DeferFrtCompareAtItsMaterializationBoundary(chip, () => { replaced = true; if (restore) chip.LoadContext(saved); else chip.Reset(); });
            switch (kind)
            {
                case 0: chip.Write8(0xfffffe01, 0x34); break;
                case 1: chip.Write16(0xfffffe80, 0x5a22); break;
                case 2: chip.Write16(0xfffffe82, 0x5a60); break;
                case 3: chip.Write32(0xffffff80, 0xaabbccdd); break;
                case 4: chip.Write32(0xffffffb0, 1); break;
                case 5: chip.Write32(0xffffffe8, 0xa55a1234); break;
                case 6: chip.Write16(0xfffffe01, 0x3412); break;
                case 7: chip.Write32(0xfffffe00, 0x12345678); break;
            }
            Assert.True(replaced); Assert.Equal(expected, io);
        }
        finally { chip.TimerOutputAChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 2)] [InlineData(true, 2)] [InlineData(false, 4)] [InlineData(true, 4)]
    public void SplitWritesStopAfterARegisterCallbackReplacesTheContext(bool restore, int size)
    {
        var chip = new Sh7095(new Bus());
        var io = (byte[])typeof(Sh7095).GetField("_io", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(chip)!;
        byte[] resetIo = (byte[])io.Clone();
        try
        {
            chip.Write8(0xfffffe03, 0xa5);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            byte[] expected = restore ? (byte[])io.Clone() : resetIo;
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20);
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0); chip.Write8(0xfffffe04, 0);
            Assert.False(chip.SerialTransmitOutput);
            bool replaced = false;
            chip.SerialTransmitChanged = high => { if (high) { chip.SerialTransmitChanged = null; replaced = true; if (restore) chip.LoadContext(saved); else chip.Reset(); } };
            if (size == 2) chip.Write16(0xfffffe02, 0x0034); else chip.Write32(0xfffffe02, 0x00340000);
            Assert.True(replaced); Assert.Equal(expected, io);
        }
        finally { chip.SerialTransmitChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 0, false)] [InlineData(true, 0, false)] [InlineData(false, 1, false)] [InlineData(true, 1, false)] [InlineData(false, 2, false)] [InlineData(true, 2, false)]
    [InlineData(false, 0, true)] [InlineData(true, 0, true)] [InlineData(false, 1, true)] [InlineData(true, 1, true)] [InlineData(false, 2, true)] [InlineData(true, 2, true)]
    public void TimerInputsStopAfterCpuOrPeripheralSynchronizationReplacesTheContext(bool restore, int input, bool duringPeripherals)
    {
        var host = new WatchdogExecutionBus(); var chip = new Sh7095(host);
        var binding = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var io = (byte[])typeof(Sh7095).GetField("_io", binding)!.GetValue(chip)!;
        byte[] resetIo = (byte[])io.Clone();
        try
        {
            chip.Write8(0xfffffe16, 0x83);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            byte[] expected = restore ? (byte[])io.Clone() : resetIo;
            bool replaced = false;
            void Replace() { replaced = true; host.ClockAction = null; if (restore) chip.LoadContext(saved); else chip.Reset(); }
            if (duringPeripherals) DeferFrtCompareAtItsMaterializationBoundary(chip, Replace);
            else
            {
                var core = chip.Cpu.GetType().BaseType!;
                core.GetField("_deferClockUpdates", binding)!.SetValue(chip.Cpu, true);
                core.GetField("_busDeadline", binding)!.SetValue(chip.Cpu, new Sh7095.CpuBus(chip).NextEventCycle);
                core.GetMethod("step", binding)!.Invoke(chip.Cpu, new object[] { 1 });
                host.ClockAction = Replace;
            }
            if (input == 0) chip.SetTimerClockInput(true); else if (input == 1) chip.SetTimerCaptureInput(true); else chip.CaptureTimerInput();
            Assert.True(replaced); Assert.Equal(expected, io);
            Assert.False((bool)typeof(Sh7095).GetField("_timerClockInput", binding)!.GetValue(chip)!);
            Assert.False((bool)typeof(Sh7095).GetField("_timerCaptureInput", binding)!.GetValue(chip)!);
        }
        finally { host.ClockAction = null; chip.TimerOutputAChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 1)] [InlineData(false, 2)] [InlineData(false, 4)]
    [InlineData(true, 1)] [InlineData(true, 2)] [InlineData(true, 4)]
    public void DivisionReadSupersededDuringWaitReturnsNoReplacementData(bool restore, int size)
    {
        var host = new WatchdogExecutionBus(); var chip = new Sh7095(host);
        try
        {
            chip.Write32(0xffffff00, 0x11223344);
            var saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            chip.Write32(0xffffff00, 3); chip.Write32(0xffffff04, 100);
            bool replaced = false;
            host.ClockAction = () =>
            {
                if (replaced || chip.Ticks < 39) return;
                replaced = true; host.ClockAction = null;
                if (restore) chip.LoadContext(saved);
                else { chip.Reset(); chip.Write32(0xffffff00, 0x11223344); }
            };
            uint value = size == 1 ? chip.Read8(0xffffff00) : size == 2 ? chip.Read16(0xffffff00) : chip.Read32(0xffffff00);
            Assert.True(replaced); Assert.Equal(0u, value);
            Assert.Equal(0x11223344u, chip.Read32(0xffffff00));
        }
        finally { host.ClockAction = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void FrtShiftArithmeticKeepsLargeElapsedValuesAndEarlierDeadlines(int select)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            int shift = 3 + select * 2, remainder = (1 << shift) - 1;
            chip.Write8(0xfffffe16, (byte)select); chip.AdvanceCycles(remainder);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var next = typeof(Sh7095).GetMethod("NextFreeRunningTimerEvent", flags)!.CreateDelegate<Func<ulong, ulong>>(chip);
            Assert.Equal(chip.Ticks + 1, next(chip.Ticks + 1));
            var advance = typeof(Sh7095).GetMethod("AdvanceFreeRunningTimer", flags)!.CreateDelegate<Action<int>>(chip);
            advance(int.MaxValue);
            long elapsed = (long)remainder + int.MaxValue;
            Assert.Equal((ushort)((elapsed >> shift) & 0xffff), chip.Read16(0xfffffe12));
            Assert.Equal(0x0e, chip.Read8(0xfffffe11) & 0x0e);
            var state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal((int)(elapsed & ((1 << shift) - 1)), System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(6100)));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void LatchedIntervalWatchdogCoalescesWithoutStoppingCounterAndRearmsOnClear()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write16(0xfffffe80, 0xa520); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var next = typeof(Sh7095).GetMethod("NextWatchdogEvent", flags)!.CreateDelegate<Func<ulong, ulong>>(chip);
            Assert.Equal(chip.Ticks + int.MaxValue, next(ulong.MaxValue));
            chip.AdvanceCycles(1027);
            Assert.Equal(1, chip.Read8(0xfffffe81));
            Assert.NotEqual(0, chip.Read8(0xfffffe80) & 0x80);
            chip.Write16(0xfffffe80, 0xa520);
            Assert.Equal(chip.Ticks + 509, next(ulong.MaxValue));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void CacheMappingChangesOnlyForEffectivePurgeTagOrValidChanges()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            var cpu = new Sh7095.CpuBus(chip);
            chip.Write8(0xfffffe92, 1); chip.Read32(0x100);
            uint version = cpu.FetchMapVersion;
            chip.Write8(0x40000200, 0); Assert.Equal(version, cpu.FetchMapVersion);
            chip.Write8(0x40000100, 0); Assert.Equal(version + 1, cpu.FetchMapVersion);
            chip.Write8(0x40000100, 0); Assert.Equal(version + 1, cpu.FetchMapVersion);
            chip.Write32(0x60000104, 0x30); version = cpu.FetchMapVersion;
            chip.Write32(0x60000104, 0x40); Assert.Equal(version, cpu.FetchMapVersion);
            Assert.Equal(0x44u, chip.Read32(0x60000104));
            chip.Write32(0x60000504, 0x40); Assert.Equal(version + 1, cpu.FetchMapVersion);
            chip.Write32(0x60000500, 0x40); Assert.Equal(version + 2, cpu.FetchMapVersion);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(true, true)]
    public void ObservedIdleInstructionsDoNotSpeculativelyReadLoopWords(bool native, bool live)
    {
        foreach (bool dt in new[] { false, true })
        {
            var host = new InterruptVectorBus(); var chip = new Sh7095(host);
            try
            {
                host.Opcodes[0x100] = dt ? (ushort)0x4010 : (ushort)0xaffe;
                host.Opcodes[0x102] = dt ? (ushort)0x8bfd : (ushort)9;
                chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native;
                chip.Cpu.UseMultiInstructionX64Blocks = native; chip.Cpu.UseNativeInlineIdle = true;
                chip.Cpu.UseLiveX64Context = live; chip.Cpu.R[0] = 100;
                var bus = new Sh7095.CpuBus(chip);
                Assert.True(bus.TryGetNativeIdleClocks(0xc0000100, 2, out _));
                chip.Write32(0xffffff40, 0x200); chip.Write16(0xffffff78, 0x1000); chip.Write16(0xffffff48, 0x56);
                Assert.False(bus.TryGetNativeIdleClocks(0xc0000100, 2, out _));
                host.FetchAddresses.Clear(); chip.Execute(1);
                Assert.DoesNotContain(0x102u, host.FetchAddresses);
                if (dt) Assert.Equal(99u, chip.Cpu.R[0]);
                if (native) Assert.Equal(1, chip.Cpu.FullNativeInstructions);
                Assert.True(chip.Cpu.AccelerateIdleLoops);
                chip.Write16(0xffffff48, 0);
                Assert.True(bus.TryGetNativeIdleClocks(0xc0000100, 2, out _));
                Assert.True(chip.Cpu.AccelerateIdleLoops);
            }
            finally { chip.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void CpuRelativeDeadlineIncludesTheExternalLimit()
    {
        var host = new InterruptVectorBus { EventLimit = 7 }; var chip = new Sh7095(host);
        try { Assert.Equal(7, new Sh7095.CpuBus(chip).CyclesUntilEvent); }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ProgressiveDmaClassifiesEachEffectiveSourceAddress()
    {
        var host = new InterruptVectorBus(); var chip = new Sh7095(host);
        try
        {
            chip.Write32(0xffffff80, 0xfffffdf8); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 4); chip.Write32(0xffffff8c, 0x5e01);
            host.Reads.Clear(); chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(8);
            Assert.Equal(new uint[] { 0x1ffffdf8, 0x1ffffdfc }, host.Reads);
            Assert.Equal(0x00ff00ffu, host.Writes[0x06000408]);
            Assert.Equal(0x84000000u, host.Writes[0x0600040c]);
            Assert.Equal(0u, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffffb0) & 4);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DivisionDeadlineStaysFrozenInStandbyAndExpiredStateIsRejected()
    {
        var chip = new Sh7095(new WatchdogExecutionBus { Opcode = 0x001b });
        try
        {
            chip.Write32(0xffffff00, 3); chip.Write32(0xffffff04, 100);
            chip.Write8(0xfffffe91, 0x80); chip.Execute(3);
            var state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            int offset = global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.DivisionStateOffset;
            ulong remaining = System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(state.AsSpan(offset)) - chip.Ticks;
            chip.AdvanceCycles(1000); chip.SaveContext(state);
            Assert.Equal(remaining, System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(state.AsSpan(offset)) - chip.Ticks);
            Assert.True(Sh7095.CanLoadContext(state)); chip.LoadContext(state);
            var invalid = (byte[])state.Clone();
            System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(invalid.AsSpan(offset), chip.Ticks);
            Assert.False(Sh7095.CanLoadContext(invalid));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DmaAccessToBusyDivisionWaitsWithoutRecursiveCpuAdvance(bool write)
    {
        var bus = new InterruptVectorBus(); var chip = new Sh7095(bus);
        try
        {
            chip.Write32(0xffffff00, 3); chip.Write32(0xffffff04, 100);
            chip.Write32(0xffffff80, write ? 0x300u : 0xffffff04u);
            chip.Write32(0xffffff84, write ? 0xffffff00u : 0x300u);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0xa01); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(1);
            byte[] pending = new byte[Sh7095.ContextSize]; chip.SaveContext(pending);
            Assert.True(Sh7095.CanLoadContext(pending)); chip.LoadContext(pending);
            chip.AdvanceCycles(37); Assert.Equal(1u, chip.Read32(0xffffff88));
            chip.AdvanceCycles(2); Assert.Equal(0u, chip.Read32(0xffffff88));
            Assert.Equal(33u, chip.Read32(0xffffff04));
            if (write) Assert.Equal(0x300u, chip.Read32(0xffffff00));
            else Assert.Equal(33u, bus.Writes[0x300]);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DivisionDeadlineWaitAndPendingContextAreExact(bool wide)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffff00, 3);
            if (wide) chip.Write32(0xffffff10, 0);
            chip.Write32(wide ? 0xffffff14u : 0xffffff04u, 100);
            ulong start = chip.Ticks;
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            chip.AdvanceCycles(38); chip.SaveContext(state);
            Assert.Equal(100u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(state.AsSpan(140 + (wide ? 0x114 : 0x104))));
            Assert.Equal(33u, chip.Read32(0xffffff04)); Assert.Equal(start + 39, chip.Ticks);
            Assert.Equal(1u, chip.Read32(0xffffff10));
            chip.LoadContext(state); Assert.Equal(33u, chip.Read32(0xffffff14)); Assert.Equal(start + 39, chip.Ticks);
            chip.Reset(); Assert.Equal(0u, chip.Read32(0xffffff04));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 0x7fffffffu, 0x00000000u)]
    [InlineData(true, 7u, 0u)]
    public void DivisionByZeroPublishesAfterSixCyclesWithDocumentedPartialResult(bool enabled, uint expected, uint high)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffff08, enabled ? 2u : 0u);
            chip.Write32(0xffffff10, 0); chip.Write32(0xffffff14, 0);
            ulong start = chip.Ticks;
            chip.AdvanceCycles(5);
            byte[] data = new byte[Sh7095.ContextSize]; chip.SaveContext(data);
            Assert.Equal(enabled ? 2 : 0, data[140 + 0x10b]);
            Assert.Equal(expected, chip.Read32(0xffffff14)); Assert.Equal(start + 6, chip.Ticks);
            Assert.Equal(high, chip.Read32(0xffffff10)); Assert.Equal(1u, chip.Read32(0xffffff08) & 1);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0xffffff40u)] [InlineData(0xffffff80u)] [InlineData(0xffffffe0u)]
    public void ForbiddenInternalDmaNeverBecomesAnExternalAccess(uint address)
    {
        var bus = new DmaBus(); var chip = new Sh7095(bus);
        try
        {
            chip.Write32(0xffffff80, address); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(1000);
            Assert.Equal(0, bus.DmaReads); Assert.Equal(0, bus.Writes);
            Assert.Equal(1u, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffffb0) & 4);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DmaNarrowWritesCannotBypassProtectionAndVectorsRemainWritableAsLongwords()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            foreach (uint address in new uint[] { 0xffffff80, 0xffffff84, 0xffffff88, 0xffffff8c, 0xffffffa0, 0xffffffa8, 0xffffffb0 })
            {
                chip.Write8(address + 3, 0xff); chip.Write16(address + 2, 0xffff);
                Assert.Equal(0u, chip.Read32(address));
            }
            chip.Write32(0xffffffa0, 0xff); chip.Write32(0xffffffa8, 0xffffff65);
            Assert.Equal(0x7fu, chip.Read32(0xffffffa0)); Assert.Equal(0x65u, chip.Read32(0xffffffa8));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void UbcEnableIsDerivedFromModeAndRestoredRegisters()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            var bus = new Sh7095.CpuBus(chip);
            var observer = (global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.ISh2InstructionObserver)bus;
            chip.Write16(0xffffff68, 0x56); Assert.False(observer.InstructionObservationEnabled);
            chip.Write16(0xffffff78, 0x1000); Assert.True(observer.InstructionObservationEnabled);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            chip.Reset(); Assert.False(observer.InstructionObservationEnabled);
            chip.LoadContext(state); Assert.True(observer.InstructionObservationEnabled);
            chip.Write16(0xffffff78, 0); Assert.False(observer.InstructionObservationEnabled);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)]
    [InlineData(false, true)] [InlineData(true, true)]
    public void UbcInstructionBreakUsesExecutedPcAndNativeBackend(bool native, bool after)
    {
        var bus = new InterruptVectorBus();
        var chip = new Sh7095(bus);
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native;
            chip.Cpu.UseMultiInstructionX64Blocks = native; chip.Cpu.UseLiveX64Context = native;
            chip.Write32(0xffffff40, 0x100);
            chip.Write16(0xffffff78, after ? (ushort)0x1400 : (ushort)0x1000);
            chip.Write16(0xffffff48, 0x56);
            chip.Cpu.StatusRegister = 0;
            chip.Execute(after ? 2 : 1);
            chip.Execute(1);
            Assert.Equal(after ? 1u : 0u, chip.Cpu.R[0]);
            Assert.Contains(48u, bus.Reads);
            Assert.Equal(after ? 0x102u : 0x100u, bus.Writes[0x1ff8]);
            Assert.Equal(0u, bus.Writes[0x1ffc]);
            Assert.Equal(0x8000, chip.Read16(0xffffff78) & 0x8000);
            Assert.Equal(0, bus.VectorFetches);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void IrlVectorsAreResolvedOnlyAtAcceptance(bool external)
    {
        for (int level = 1; level <= 15; level++)
        {
            var bus = new InterruptVectorBus(); var chip = new Sh7095(bus);
            try
            {
                chip.Write8(0xfffffee1, external ? (byte)1 : (byte)0);
                chip.SetIrlInputs((byte)(15 - level));
                Assert.Equal(0, bus.VectorFetches);
                chip.Execute(1); Assert.Equal(0, bus.VectorFetches);
                chip.Cpu.StatusRegister = 0; chip.Execute(1);
                Assert.Contains((uint)((external ? 90 : 64 + (level >> 1)) * 4), bus.Reads);
                Assert.Equal(external ? 1 : 0, bus.VectorFetches);
            }
            finally { chip.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void UbcSequenceAndPendingRequestSurviveSaveRestore()
    {
        var chip = new Sh7095(new InterruptVectorBus());
        try
        {
            chip.Write16(0xffffff78, 0x1010);
            chip.Write32(0xffffff40, 0x400); chip.Write16(0xffffff48, 0xa4);
            chip.Write32(0xffffff60, 0x500); chip.Write16(0xffffff68, 0xa8);
            chip.ObserveExternalBusCycle(0x400, 0, false); // EBBE disabled: no match.
            Assert.Equal(0, chip.Read16(0xffffff78) & 0xc0c0);
            chip.Write16(0xffffff78, 0x3010);
            chip.ObserveExternalBusCycle(0x400, 0, false);
            var state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            chip.Reset(); chip.LoadContext(state);
            chip.ObserveExternalBusCycle(0x500, 7, true);
            Assert.Equal(0x4040, chip.Read16(0xffffff78) & 0xc0c0);
            chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            chip.Write16(0xffffff78, 0); Assert.Equal(0, chip.Read16(0xffffff78));
            chip.Write16(0xffffff68, 0); chip.Write32(0xffffff40, 0x80000400);
            chip.Write16(0xffffff78, 0x3000); chip.ObserveExternalBusCycle(0x400, 0, false);
            Assert.Equal(0, chip.Read16(0xffffff78) & 0xc0c0);
            chip.Write32(0xffffff44, 0x80000000); chip.ObserveExternalBusCycle(0x400, 0, false);
            Assert.Equal(0x4000, chip.Read16(0xffffff78) & 0xc0c0);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(true, true)]
    public void UbcDelaySlotBreakWaitsForBranchCompletion(bool native, bool live)
    {
        var bus = new InterruptVectorBus(); bus.Opcodes[0x100] = 0xa001;
        var chip = new Sh7095(bus);
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native;
            chip.Cpu.UseMultiInstructionX64Blocks = native; chip.Cpu.UseLiveX64Context = live;
            chip.Write32(0xffffff40, 0x102); chip.Write16(0xffffff78, 0x1000); chip.Write16(0xffffff48, 0x56);
            chip.Cpu.StatusRegister = 0;
            chip.Execute(1); chip.Execute(1);
            Assert.Equal(1u, chip.Cpu.R[0]); Assert.DoesNotContain(48u, bus.Reads);
            chip.Execute(1); Assert.Equal(0x106u, bus.Writes[0x1ff8]);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions >= 2);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void UbcDataCyclesDistinguishCpuAndDma(bool dma)
    {
        var chip = new Sh7095(new DmaBus());
        try
        {
            chip.Write32(0xffffff40, 0x06000303); // Longword alignment ignores address bits 1:0.
            chip.Write16(0xffffff78, 0x1000); chip.Write16(0xffffff48, dma ? (ushort)0xa7 : (ushort)0x67);
            if (dma)
            {
                chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
                chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1);
                chip.AdvanceCycles(2);
            }
            else new Sh7095.CpuBus(chip).Read32(0x06000300);
            Assert.Equal(dma ? 0x4000 : 0x8000, chip.Read16(0xffffff78) & 0xc0c0);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void IrlExternalVectorRequiresConnectedHostBeforeStackMutation()
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.Write8(0xfffffee1, 1); chip.SetIrlInputs(0); chip.Cpu.StatusRegister = 0;
            uint stack = chip.Cpu.R[15];
            Assert.Throws<InvalidOperationException>(() => chip.Execute(1));
            Assert.Equal(stack, chip.Cpu.R[15]);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    private sealed class InterruptVectorBus : ISh2Bus,
        global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Interfaces.ISh7095InterruptVectorBus
    {
        public readonly Dictionary<uint, ushort> Opcodes = [];
        public readonly List<uint> Reads = [];
        public readonly Dictionary<uint, uint> Writes = [];
        public int VectorFetches;
        public int EventLimit = int.MaxValue;
        public int CyclesUntilEvent => EventLimit;
        public readonly List<uint> FetchAddresses = [];
        public byte FetchInterruptVector(int level) { VectorFetches++; return 90; }
        public byte Read8(uint address) => 0;
        public ushort Read16(uint address)
        {
            FetchAddresses.Add(address);
            return Opcodes.TryGetValue(address, out ushort opcode) ? opcode
                : address is 0x100 or 0x102 ? (ushort)0x7001 : (ushort)0x0009;
        }
        public uint Read32(uint address)
        {
            Reads.Add(address);
            return address switch { 0 => 0x100, 4 => 0x2000, _ => 0x300 };
        }
        public void Write8(uint address, byte value) { }
        public void Write16(uint address, ushort value) { }
        public void Write32(uint address, uint value) => Writes[address] = value;
    }

    [Fact]
    public void MemoryAreaBoundariesMatchHardwareWithoutChangingUndefinedRouting()
    {
        var type = typeof(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095);
        var decode = type.GetMethod("DecodeArea", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var compatible = type.GetMethod("DecodeCompatibleRegion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .CreateDelegate<Func<uint, uint>>();
        (uint First, uint Last, string Area)[] regions =
        [
            (0, 0x07ffffff, "Cached"), (0x08000000, 0x1fffffff, "Reserved"),
            (0x20000000, 0x27ffffff, "CacheThrough"), (0x28000000, 0x3fffffff, "Reserved"),
            (0x40000000, 0x47ffffff, "AssociativePurge"), (0x48000000, 0x5fffffff, "Reserved"),
            (0x60000000, 0x7fffffff, "AddressArray"), (0x80000000, 0xbfffffff, "Reserved"),
            (0xc0000000, 0xc0000fff, "DataArray"), (0xc0001000, 0xffff7fff, "Reserved"),
            (0xffff8000, 0xffffbfff, "SdramMode"), (0xffffc000, 0xfffffdff, "Reserved"),
            (0xfffffe00, uint.MaxValue, "InternalRegisters")
        ];
        foreach (var region in regions)
        foreach (uint address in new[] { region.First, region.Last })
        {
            Assert.Equal(region.Area, decode.Invoke(null, [address])!.ToString());
            Assert.Equal(address >> 29, compatible(address));
        }
    }

    [Theory]
    [InlineData(0xffffffe0u, 0x03f0u, 0x1ff7u)]
    [InlineData(0xffffffe4u, 0x00fcu, 0x00fcu)]
    [InlineData(0xffffffe8u, 0xaaffu, 0xffffu)]
    [InlineData(0xffffffecu, 0u, 0xfefcu)]
    [InlineData(0xfffffff0u, 0u, 0x78u)]
    [InlineData(0xfffffff4u, 0u, 0xffu)]
    [InlineData(0xfffffff8u, 0u, 0xffu)]
    public void BscWidthsKeyAndReservedBits(uint address, uint initial, uint expected)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            Assert.Equal(initial, chip.Read32(address));
            chip.Write32(address, 0xffffffff); Assert.Equal(initial, chip.Read32(address));
            chip.Write16(address, 0xffff); chip.Write16(address + 2, 0xffff);
            chip.Write8(address + 2, 0xff); chip.Write8(address + 3, 0xff);
            Assert.Equal(initial, chip.Read32(address));
            chip.Write32(address, 0xa55affff);
            Assert.Equal(expected, chip.Read32(address)); Assert.Equal((ushort)expected, chip.Read16(address + 2));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void BscRefreshAcknowledgeSurvivesContextAndMasterIsReadOnly()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus(), true);
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0000); Assert.Equal(0x8000u, chip.Read32(0xffffffe0));
            chip.Write32(0xffffffec, 0xa55affff); Assert.Equal(0xfef4u, chip.Read32(0xffffffec));
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize];
            chip.SaveContext(state); state[140 + 0x1f3] = 0x80; chip.LoadContext(state);
            chip.Write32(0xfffffff0, 0xa55a0000);
            chip.SaveContext(state); Assert.Equal(0x80, state[140 + 0x1f3]);
            Assert.Equal(0x80, chip.Read16(0xfffffff2));
            chip.SaveContext(state); chip.Reset(); chip.LoadContext(state);
            chip.Write32(0xfffffff0, 0xa55a0000); Assert.Equal(0u, chip.Read32(0xfffffff0));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void WatchdogOverflowNeedsAReadAndPreservesAcknowledgeAcrossState()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa580); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa520); chip.AdvanceCycles(512);
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize];
            chip.SaveContext(state); Assert.NotEqual(0, state[140 + 0x80] & 0x80);
            chip.Write16(0xfffffe80, 0xa500); chip.SaveContext(state);
            Assert.NotEqual(0, state[140 + 0x80] & 0x80);
            Assert.Equal(0x98, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa580); chip.SaveContext(state); // Writing one cannot clear OVF.
            chip.Reset(); chip.LoadContext(state);
            chip.Write16(0xfffffe80, 0xa500); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0x5a75); Assert.Equal(0x75, chip.Read8(0xfffffe81));
            chip.Write16(0xfffffe80, 0x007f); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Reset(); Assert.Equal(0x18, chip.Read8(0xfffffe80));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory, InlineData(6145), InlineData(6146)]
    public void ContextRejectsReservedRegisterFlagBits(int offset)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize];
            chip.SaveContext(state); state[offset] = 4;
            Assert.False(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.CanLoadContext(state));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x00, 10)] [InlineData(0x20, 11)] [InlineData(0x30, 11)]
    [InlineData(0x40, 9)] [InlineData(0x48, 10)] [InlineData(0x04, 11)] [InlineData(0x64, 10)]
    [InlineData(0x01, 10)] [InlineData(0x02, 10)] [InlineData(0x03, 10)]
    public void SerialAsyncPinsRoundTripFormatsAndClockSelections(byte mode, int length)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            int period = 128 * 2 * (1 << ((mode & 3) * 2));
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, mode); chip.Write8(0xfffffe01, 1); }
            a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, 0x10);
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0xa5); a.Write8(0xfffffe04, 1);
            Assert.False(a.SerialTransmitOutput);
            a.AdvanceCycles(period * length); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            Assert.Equal((mode & 0x40) == 0 ? 0xa5 : 0x25, b.Read8(0xfffffe05));
            Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x78);
            Assert.Equal(0x84, a.Read8(0xfffffe04) & 0x84); Assert.True(a.SerialTransmitOutput);
        }
        finally { a.SerialTransmitChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SerialSynchronousPinsShiftOnFallingAndReceiveOnRising(bool internalClock)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, 0x80); chip.Write8(0xfffffe01, 1); }
            a.Write8(0xfffffe02, internalClock ? (byte)0x20 : (byte)0x22); b.Write8(0xfffffe02, 0x12);
            var clocks = new List<bool>();
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            if (internalClock) a.SerialClockChanged = level => { clocks.Add(level); b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x96); a.Write8(0xfffffe04, 0);
            if (internalClock) a.AdvanceCycles(256);
            else for (int bit = 0; bit < 8; bit++)
            {
                a.AdvanceCycles(16); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(false); b.SetSerialClockInput(false);
                Assert.Equal(((0x96 >> bit) & 1) != 0, a.SerialTransmitOutput);
                Assert.Equal(0, b.Read8(0xfffffe04) & 0x40);
                a.AdvanceCycles(16); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(true); b.SetSerialClockInput(true);
            }
            Assert.Equal(0x96, b.Read8(0xfffffe05)); Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x78);
            Assert.True(a.SerialTransmitOutput); // MSB is retained in synchronous mode.
            if (internalClock) { Assert.Equal(16, clocks.Count); Assert.True(a.SerialClockOutput); }
        }
        finally { a.SerialTransmitChanged = null; a.SerialClockChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Fact]
    public void SerialTdrTsrBufferingProtectsStatusAndPreservesThreeBytes()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            var sent = new List<byte>(); chip.SerialTransmitted = sent.Add;
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0xa4);
            chip.Write8(0xfffffe03, 0x12); chip.Write8(0xfffffe04, 0); chip.AdvanceCycles(1280);
            Assert.Empty(sent); // TDRE was not read, so its clear is rejected.
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe04, 0);
            Assert.Equal(0x80, chip.Read8(0xfffffe04) & 0x84);
            chip.Write8(0xfffffe03, 0x34); chip.Write8(0xfffffe04, 0);
            Assert.Equal(0, chip.Read8(0xfffffe04) & 0x84);
            chip.AdvanceCycles(1151); Assert.Equal(0, chip.Read8(0xfffffe04) & 0x80);
            chip.AdvanceCycles(1); Assert.Equal(0x80, chip.Read8(0xfffffe04) & 0x84);
            chip.Write8(0xfffffe03, 0x56); chip.Write8(0xfffffe04, 0);
            chip.AdvanceCycles(128); Assert.Equal(new byte[] { 0x12 }, sent);
            chip.AdvanceCycles(2560); Assert.Equal(new byte[] { 0x12, 0x34, 0x56 }, sent);
            Assert.True(chip.SerialTransmitOutput);
            Assert.Equal(0x84, chip.Read8(0xfffffe04) & 0x84);
            chip.ReceiveSerial(0xff); chip.Write8(0xfffffe05, 0xff); Assert.Equal(0, chip.Read8(0xfffffe05));
        }
        finally { chip.SerialTransmitted = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SerialPinsRestoreMidFrameWithoutSyntheticEdges(bool sync)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, sync ? (byte)0x80 : (byte)0x20); chip.Write8(0xfffffe01, 0); }
            a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, sync ? (byte)0x12 : (byte)0x10);
            var edges = new List<(ulong, bool)>();
            a.SerialTransmitChanged = level => { edges.Add((a.Ticks, level)); b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            if (sync) a.SerialClockChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x5a); a.Write8(0xfffffe04, 0);
            int period = sync ? 16 : 128;
            a.AdvanceCycles(period * 5 + period / 4); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            byte[] sa = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize], sb = new byte[sa.Length];
            a.SaveContext(sa); b.SaveContext(sb); edges.Clear();
            a.AdvanceCycles(period * 8); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            byte[] ea = new byte[sa.Length], eb = new byte[sa.Length]; a.SaveContext(ea); b.SaveContext(eb); var trace = edges.ToArray();
            a.LoadContext(sa); b.LoadContext(sb); edges.Clear();
            a.AdvanceCycles(period * 8); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            a.SaveContext(sa); b.SaveContext(sb);
            Assert.Equal(ea, sa); Assert.Equal(eb, sb); Assert.Equal(trace, edges); Assert.Equal(0x5a, b.Read8(0xfffffe05));
        }
        finally { a.SerialTransmitChanged = null; a.SerialClockChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Theory]
    [InlineData(false, false, 0)] [InlineData(true, false, 8)] [InlineData(false, true, 16)] [InlineData(true, true, 24)]
    public void SerialReceivePinsDetectParityFramingAndProtectErrorClear(bool badParity, bool badStop, int errors)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe00, 0x20); chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x10);
            void Bit(bool level) { chip.SetSerialReceiveInput(level); chip.AdvanceCycles(128); }
            Bit(false); for (int bit = 0; bit < 8; bit++) Bit(((0x55 >> bit) & 1) != 0);
            Bit(badParity); Bit(!badStop); chip.SetSerialReceiveInput(true);
            Assert.Equal(0x55, chip.Read8(0xfffffe05));
            chip.Write8(0xfffffe04, 0x84); // No status read: errors/RDRF cannot be cleared yet.
            Assert.Equal(errors, chip.Read8(0xfffffe04) & 0x38);
            Assert.Equal(errors == 0 ? 0x40 : 0, chip.Read8(0xfffffe04) & 0x40);
            chip.Write8(0xfffffe04, 0x84); Assert.Equal(0, chip.Read8(0xfffffe04) & 0x78);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialMultiprocessorFiltersDataUntilAnAddressFrame()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe00, 4); chip.Write8(0xfffffe02, 0x18);
            chip.ReceiveSerial(0x12, false); Assert.Equal(0, chip.Read8(0xfffffe04) & 0x40);
            chip.ReceiveSerial(0x34, true); Assert.Equal(0x42, chip.Read8(0xfffffe04) & 0x42);
            Assert.Equal(0, chip.Read8(0xfffffe02) & 8); Assert.Equal(0x34, chip.Read8(0xfffffe05));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialAsynchronousExternalClockDividesBySixteenAndRestoresPartialPulses()
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            a.Write8(0xfffffe02, 0x22); b.Write8(0xfffffe02, 0x12);
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x69); a.Write8(0xfffffe04, 0);
            void Pulse()
            {
                a.AdvanceCycles(4); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(false); b.SetSerialClockInput(false);
                a.AdvanceCycles(4); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(true); b.SetSerialClockInput(true);
            }
            for (int i = 0; i < 70; i++) Pulse();
            byte[] sa = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize], sb = new byte[sa.Length];
            a.SaveContext(sa); b.SaveContext(sb);
            void Finish()
            {
                for (int i = 71; i <= 161; i++)
                {
                    Pulse();
                    if (i == 151) Assert.Equal(0, b.Read8(0xfffffe04) & 0x40);
                    if (i == 152) Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x40);
                }
            }
            Finish(); byte[] ea = new byte[sa.Length], eb = new byte[sa.Length]; a.SaveContext(ea); b.SaveContext(eb);
            a.LoadContext(sa); b.LoadContext(sb); Finish(); a.SaveContext(sa); b.SaveContext(sb);
            Assert.Equal(ea, sa); Assert.Equal(eb, sb); Assert.Equal(0x69, b.Read8(0xfffffe05));
        }
        finally { a.SerialTransmitChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Fact]
    public void SerialAsynchronousClockOutputRunsIndependentlyAtTheBaudRate()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            var edges = new List<(ulong, bool)>();
            chip.SerialClockChanged = level => edges.Add((chip.Ticks, level));
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 1); chip.AdvanceCycles(256);
            Assert.Equal(new[] { (64UL, false), (128UL, true), (192UL, false), (256UL, true) }, edges);
            Assert.True(chip.SerialClockIsOutput); Assert.True(chip.SerialClockOutput);
        }
        finally { chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SerialFullDuplexKeepsBothShiftRegistersIndependent(bool synchronous)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, synchronous ? (byte)0x80 : (byte)0); chip.Write8(0xfffffe01, 0); }
            a.Write8(0xfffffe02, 0x30); b.Write8(0xfffffe02, synchronous ? (byte)0x32 : (byte)0x30);
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            b.SerialTransmitChanged = a.SetSerialReceiveInput;
            if (synchronous) a.SerialClockChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            foreach (var pair in new[] { (a, (byte)0x3c), (b, (byte)0xa5) })
            { pair.Item1.Read8(0xfffffe04); pair.Item1.Write8(0xfffffe03, pair.Item2); pair.Item1.Write8(0xfffffe04, 0); }
            if (synchronous) a.AdvanceCycles(128);
            else for (int step = 0; step < 20; step++)
            {
                a.AdvanceCycles(64); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            }
            Assert.Equal(0xa5, a.Read8(0xfffffe05)); Assert.Equal(0x3c, b.Read8(0xfffffe05));
            Assert.Equal(0x40, a.Read8(0xfffffe04) & 0x78); Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x78);
        }
        finally
        {
            a.SerialTransmitChanged = b.SerialTransmitChanged = null; a.SerialClockChanged = null;
            try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void SerialDmaRequestsNeedEnablesAndAcknowledgeTheInternalDataRegisters()
    {
        var memory = new global::RetroMediaLab.Chips.Tests.CPU.Hitachi.Sh2Tests.MemoryBus();
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe02, 0x10); chip.ReceiveSerial(0x5a); Assert.False(chip.SerialReceiveDmaRequest);
            chip.Write8(0xfffffe02, 0x50); Assert.True(chip.SerialReceiveDmaRequest);
            chip.Write8(0xfffffe72, 0xfd); Assert.Equal(1, chip.Read8(0xfffffe72));
            chip.Write32(0xffffff90, 0xfffffe05); chip.Write32(0xffffff94, 0x300);
            chip.Write32(0xffffff98, 1); chip.Write32(0xffffff9c, 0x4045); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(2);
            Assert.Equal(0x5a, memory.Read8(0x300)); Assert.False(chip.SerialReceiveDmaRequest);
            Assert.Equal(0u, chip.Read32(0xffffff98)); Assert.Equal(2u, chip.Read32(0xffffff9c) & 2);
            chip.Write32(0xffffff94, 0x301); chip.Write32(0xffffff98, 1); chip.Write32(0xffffff9c, 0x4045);
            chip.ReceiveSerial(0x6b); chip.AdvanceCycles(2); Assert.Equal(0x6b, memory.Read8(0x301));
            chip.Reset(); memory.Write8(0x300, 0x12); memory.Write8(0x301, 0x34);
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20); Assert.False(chip.SerialTransmitDmaRequest);
            chip.Write8(0xfffffe02, 0xa0); Assert.True(chip.SerialTransmitDmaRequest);
            var sent = new List<byte>(); chip.SerialTransmitted = sent.Add;
            chip.Write8(0xfffffe71, 2); chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0xfffffe03);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x1045); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(4); Assert.Equal(0u, chip.Read32(0xffffff88));
            Assert.False(chip.SerialTransmitDmaRequest); // TSR busy and second byte waiting in TDR.
            chip.AdvanceCycles(2560); Assert.Equal(new byte[] { 0x12, 0x34 }, sent);
            Assert.True(chip.SerialTransmitDmaRequest);
        }
        finally { chip.SerialTransmitted = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialReceiveDmaDoesNotConsumeCyclesBeforeTheRequestExists()
    {
        var memory = new global::RetroMediaLab.Chips.Tests.CPU.Hitachi.Sh2Tests.MemoryBus();
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x50); chip.Write8(0xfffffe72, 1);
            chip.Write32(0xffffff90, 0xfffffe05); chip.Write32(0xffffff94, 0x300);
            chip.Write32(0xffffff98, 1); chip.Write32(0xffffff9c, 0x4045); chip.Write32(0xffffffb0, 1);
            chip.SetSerialReceiveInput(false); chip.AdvanceCycles(128);
            for (int bit = 0; bit < 8; bit++) { chip.SetSerialReceiveInput(((0x5a >> bit) & 1) != 0); chip.AdvanceCycles(128); }
            chip.SetSerialReceiveInput(true); chip.AdvanceCycles(63);
            Assert.False(chip.SerialReceiveDmaRequest); Assert.Equal(0, memory.Read8(0x300));
            chip.AdvanceCycles(1); Assert.True(chip.SerialReceiveDmaRequest); Assert.Equal(0, memory.Read8(0x300));
            chip.AdvanceCycles(1); Assert.Equal(0, memory.Read8(0x300));
            chip.AdvanceCycles(1); Assert.Equal(0x5a, memory.Read8(0x300)); Assert.False(chip.SerialReceiveDmaRequest);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialSynchronousOverrunKeepsTheBufferedTsrUntilErrorsAreCleared()
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, 0x80); chip.Write8(0xfffffe01, 0); }
            a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, 0x32);
            var sent = new List<byte>(); b.SerialTransmitted = sent.Add;
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            a.SerialClockChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            void Send(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095 chip, byte data, byte flags = 0x40)
            { chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, data); chip.Write8(0xfffffe04, flags); }
            Send(b, 0xaa); Send(a, 0x11); a.AdvanceCycles(128);
            Send(b, 0xbb); Send(a, 0x22); a.AdvanceCycles(16); Send(b, 0xcc); a.AdvanceCycles(112);
            Assert.Equal(0x60, b.Read8(0xfffffe04) & 0x60); Assert.Equal(0x11, b.Read8(0xfffffe05));
            Assert.Equal(new byte[] { 0xaa, 0xbb }, sent);
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize]; b.SaveContext(state);
            b.Reset(); b.LoadContext(state); b.Read8(0xfffffe04); b.Write8(0xfffffe04, 0x84);
            Send(a, 0x33); a.AdvanceCycles(128);
            Assert.Equal(new byte[] { 0xaa, 0xbb, 0xcc }, sent); Assert.Equal(0x33, b.Read8(0xfffffe05));
        }
        finally
        {
            a.SerialTransmitChanged = null; a.SerialClockChanged = null; b.SerialTransmitted = null;
            try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void SerialTendInterruptPrecedesTheEndOfTheStopBit()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe60, 0x30); chip.Write8(0xfffffe65, 0x63);
            chip.Write8(0xfffffe02, 0x24); chip.Cpu.StatusRegister = 0;
            var sent = new List<byte>(); chip.SerialTransmitted = sent.Add;
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0x5a); chip.Write8(0xfffffe04, 0);
            Assert.False(chip.Cpu.InterruptReady); chip.AdvanceCycles(1151); Assert.False(chip.Cpu.InterruptReady);
            chip.AdvanceCycles(1); Assert.True(chip.Cpu.InterruptReady); Assert.Empty(sent);
            chip.AdvanceCycles(128); Assert.Equal(new byte[] { 0x5a }, sent);
        }
        finally { chip.SerialTransmitted = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6149, 13)] [InlineData(6150, 200)] [InlineData(6153, 2)]
    [InlineData(6154, 12)] [InlineData(6160, 16)] [InlineData(6161, 16)]
    public void ContextRejectsInvalidSerialCounters(int offset, byte value)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize]; chip.SaveContext(state);
            state[offset] = value; Assert.False(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.CanLoadContext(state));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialResetDrivesTheTransmitLineBackToMark()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            var levels = new List<bool>(); chip.SerialTransmitChanged = levels.Add;
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20);
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0); chip.Write8(0xfffffe04, 0);
            Assert.False(chip.SerialTransmitOutput); chip.Reset(); Assert.True(chip.SerialTransmitOutput);
            Assert.Equal(new[] { false, true }, levels); Assert.Equal(0x84, chip.Read8(0xfffffe04));
        }
        finally { chip.SerialTransmitChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DisabledSerialHasNoDeadlineAndEmitsNoClockOrDataEdges()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            int edges = 0; chip.SerialTransmitChanged = _ => edges++; chip.SerialClockChanged = _ => edges++;
            var next = chip.GetType().GetMethod("NextSerialEvent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .CreateDelegate<Func<ulong, ulong>>(chip);
            Assert.Equal(ulong.MaxValue, next(ulong.MaxValue));
            chip.AdvanceCycles(1000000);
            Assert.Equal(0, edges); Assert.Equal(ulong.MaxValue, next(ulong.MaxValue));
            Assert.True(chip.SerialTransmitOutput); Assert.False(chip.SerialClockIsOutput);
        }
        finally { chip.SerialTransmitChanged = null; chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, false)] [InlineData(false, true)]
    [InlineData(true, false)] [InlineData(true, true)]
    public void TypedResetPreservesOnlyManualBscState(bool manual, bool slave)
    {
        var chip = new Sh7095(new Bus(), slave);
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0123);
            chip.Write32(0xffffffe4, 0xa55a0054);
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.Write32(0xffffffec, 0xa55a0100);
            chip.Write32(0xfffffff0, 0xa55a0048);
            chip.Write32(0xfffffff4, 0xa55a0012);
            chip.Write32(0xfffffff8, 0xa55a0034);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            io[0x1f3] |= 0x80;
            chip.Read32(0xfffffff0); // Preserve the read-before-clear latch as well.
            chip.AdvanceCycles(37);
            uint[] before = Enumerable.Range(0, 7).Select(n => chip.Read32(0xffffffe0u + (uint)n * 4)).ToArray();
            chip.Write8(0xfffffe02, 0x30);
            chip.Write16(0xfffffe12, 0x1234);
            chip.Write32(0xffffff80, 0x06000300);
            chip.Reset(manual ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);
            uint[] expected = manual ? before : new uint[] { slave ? 0x83f0u : 0x03f0u, 0xfc, 0xaaff, 0, 0, 0, 0 };
            Assert.Equal(expected, Enumerable.Range(0, 7).Select(n => chip.Read32(0xffffffe0u + (uint)n * 4)).ToArray());
            Assert.Equal(manual ? 37ul : 0ul, chip.Ticks);
            Assert.Equal(0, chip.Read8(0xfffffe02));
            Assert.Equal(0x84, chip.Read8(0xfffffe04));
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            Assert.Equal(0, chip.Read16(0xfffffe12));
            Assert.Equal(0u, chip.Read32(0xffffff80));
            Assert.True(chip.SerialTransmitOutput);
            Assert.Equal(manual, (bool)typeof(Sh7095).GetField("_refreshCompareRead", flags)!.GetValue(chip)!);
            if (manual)
            {
                chip.Write32(0xfffffff0, 0xa55a0048);
                Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            }
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2)] [InlineData(255)]
    public void InvalidResetTypeIsRejectedWithoutMutation(byte type)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.AdvanceCycles(37);
            byte[] before = new byte[Sh7095.ContextSize], after = new byte[Sh7095.ContextSize];
            chip.SaveContext(before);
            Assert.Throws<ArgumentOutOfRangeException>(() => chip.Reset((Sh7095ResetType)type));
            chip.SaveContext(after);
            Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ManualResetFromWatchdogCallbackStopsTheOldSlice()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.WatchdogOverflowChanged = active => { if (active) chip.Reset(Sh7095ResetType.Manual); };
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(1000);
            Assert.Equal(2ul, chip.Ticks);
            Assert.Equal(0x1234u, chip.Read32(0xffffffe8));
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            Assert.False(chip.WatchdogOverflowActive);
        }
        finally { chip.WatchdogOverflowChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, false)] [InlineData(false, true)]
    [InlineData(true, false)] [InlineData(true, true)]
    public void ResetTypeAndLegacyWarmSelectMatchingVectors(bool manual, bool legacy)
    {
        var chip = new Sh7095(new ResetVectorBus());
        try
        {
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.AdvanceCycles(13);
            if (legacy) chip.Reset(manual);
            else chip.Reset(manual ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);
            Assert.Equal(manual ? 0x300u : 0x100u, chip.Cpu.ProgramCounter);
            Assert.Equal(manual ? 0x4000u : 0x2000u, chip.Cpu.R[15]);
            Assert.Equal(manual ? 13ul : 0ul, chip.Ticks);
            Assert.Equal(manual ? 0x1234u : 0xaaffu, chip.Read32(0xffffffe8));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0, 0)] [InlineData(1, 4)] [InlineData(2, 16)] [InlineData(3, 64)]
    [InlineData(4, 256)] [InlineData(5, 1024)] [InlineData(6, 2048)] [InlineData(7, 4096)]
    public void RefreshCounterUsesDocumentedDivisorsAndCompare(int select, int divisor)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a0003);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(select << 3));
            if (divisor == 0)
            {
                chip.AdvanceCycles(100000);
                Assert.Equal(0u, chip.Read32(0xfffffff4));
                Assert.Equal(0u, chip.Read32(0xfffffff0));
                return;
            }
            chip.AdvanceCycles(divisor * 3 - 1);
            Assert.Equal(2u, chip.Read32(0xfffffff4));
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            chip.AdvanceCycles(1);
            Assert.Equal(0u, chip.Read32(0xfffffff4));
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(select << 3));
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void RefreshInterruptUsesItsOwnVectorAndEnable(bool enabled)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffee3, 0x50); chip.Write8(0xfffffee4, 0x31); chip.Write8(0xfffffee5, 0x63);
            chip.Write32(0xfffffff8, 0xa55a0001);
            chip.Write32(0xfffffff0, enabled ? 0xa55a0048u : 0xa55a0008u);
            chip.AdvanceCycles(4);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.Equal(enabled ? 0x63 : 0, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void RefreshCounterWrapsAndPreservesPhaseAcrossManualResetAndContext()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff4, 0xa55a00ff);
            chip.Write32(0xfffffff8, 0xa55a0000);
            chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(3);
            chip.Reset(Sh7095ResetType.Manual); // Phase must be materialized before the other peripherals reset.
            Assert.Equal(3ul, chip.Ticks);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            chip.AdvanceCycles(1);
            Assert.Equal(0u, chip.Read32(0xfffffff4));
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            byte[] expected = new byte[state.Length]; chip.SaveContext(expected);
            chip.LoadContext(state); chip.AdvanceCycles(1);
            Assert.Equal(0u, chip.Read32(0xfffffff4));
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual);
            Assert.Equal(expected, actual);
            chip.Reset();
            chip.Write32(0xfffffff8, 0xa55a0002); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(3); Assert.Equal(0u, chip.Read32(0xfffffff4));
            chip.AdvanceCycles(1); Assert.Equal(1u, chip.Read32(0xfffffff4));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void InvalidRefreshPhaseIsRejectedWithoutMutation(bool active)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff0, active ? 0xa55a0008u : 0xa55a0000u); chip.AdvanceCycles(3);
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone(); invalid[6204] = active ? (byte)4 : (byte)1;
            Assert.False(Sh7095.CanLoadContext(invalid));
            Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(7, 1, 100, true)] [InlineData(1, 7, 3, true)]
    [InlineData(0, 1, 100, true)] [InlineData(1, 0, 3, true)]
    [InlineData(1, 1, 3, false)] [InlineData(1, 9, 3, false)]
    public void RefreshClockChangesResetOnlyTheDividerPhase(int previous, int next, int cycles, bool reset)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a00ff);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(previous << 3));
            chip.AdvanceCycles(cycles);
            uint counter = chip.Read32(0xfffffff4);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(next << 3));
            Assert.Equal(counter, chip.Read32(0xfffffff4));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(reset ? 0 : cycles, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(6204)));
            Assert.True(Sh7095.CanLoadContext(state));
            chip.LoadContext(state);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual); Assert.Equal(state, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ClearingRefreshCompareFlagKeepsTheDividerPhase()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a0001); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(7); Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            chip.Write32(0xfffffff0, 0xa55a0008);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(3, state[6204]);
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            chip.AdvanceCycles(1); Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, 0x08, true)] [InlineData(false, 0x00, false)]
    [InlineData(false, 0x0c, false)] [InlineData(true, 0x08, false)]
    public void RefreshRequestIsSeparateFromCompareAndSurvivesManualReset(bool slave, uint mode, bool expected)
    {
        var chip = new Sh7095(new Bus(), slave);
        try
        {
            chip.Write32(0xffffffec, 0xa55a0000u | mode);
            chip.Write32(0xfffffff8, 0xa55a0001);
            chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(4);
            Assert.Equal(expected, chip.RefreshPending);
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            chip.Write32(0xfffffff0, 0xa55a0008);
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            Assert.Equal(expected, chip.RefreshPending);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            chip.Reset(Sh7095ResetType.Manual); Assert.Equal(expected, chip.RefreshPending);
            chip.Reset(); Assert.False(chip.RefreshPending);
            chip.LoadContext(state); Assert.Equal(expected, chip.RefreshPending);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual); Assert.Equal(state, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, 8)] [InlineData(true, 2)]
    public void ReentrantManualResetKeepsRefreshCyclesBeforePeripheralCallbacks(bool watchdog, int phase)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffffec, 0xa55a0008);
            chip.Write32(0xfffffff8, 0xa55a0001);
            chip.Write32(0xfffffff0, 0xa55a0010);
            chip.AdvanceCycles(16);
            Assert.True(chip.RefreshPending);
            chip.Write32(0xfffffff8, 0xa55a00ff);
            chip.Write32(0xfffffff4, 0xa55a0007);
            chip.Write32(0xfffffff0, 0xa55a0010);
            var binding = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var next = typeof(Sh7095).GetMethod("NextRefreshEvent", binding)!.CreateDelegate<Func<ulong, ulong>>(chip);
            ulong deadline = next(ulong.MaxValue);
            if (watchdog)
            {
                chip.WatchdogOverflowChanged = active => { if (active) chip.Reset(Sh7095ResetType.Manual); };
                chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            }
            else
            {
                chip.TimerOutputAChanged = active => { if (active) chip.Reset(Sh7095ResetType.Manual); };
                chip.Write16(0xfffffe12, 0);
                chip.Write8(0xfffffe17, 0xe2); chip.Write16(0xfffffe14, 1);
            }
            chip.AdvanceCycles(100);
            Assert.Equal(16ul + (ulong)phase, chip.Ticks);
            Assert.Equal(7u, chip.Read32(0xfffffff4));
            Assert.Equal(deadline + (ulong)phase, next(ulong.MaxValue)); // Logical coalescing sentinel follows Ticks; hardware state below remains exact.
            Assert.True(chip.RefreshPending);
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(phase, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(6204)));
            chip.AdvanceCycles(16 - phase);
            Assert.Equal(8u, chip.Read32(0xfffffff4));
            Assert.Equal(deadline + 16, next(ulong.MaxValue));
        }
        finally { chip.WatchdogOverflowChanged = null; chip.TimerOutputAChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Fact]
    public void NegativeCyclesAreRejectedBeforeAnyStateOrExternalClockChanges()
    {
        var bus = new WatchdogExecutionBus(); var chip = new Sh7095(bus);
        try
        {
            chip.AdvanceCycles(12);
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            int calls = bus.AdvanceCalls;
            Assert.Throws<ArgumentOutOfRangeException>(() => chip.AdvanceCycles(-1));
            Assert.Equal(calls, bus.AdvanceCalls);
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ACurrentWatchdogOutputDeadlineIsConsumedWithoutLooping()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Sh7095).GetField("_watchdogReleaseAt", flags)!.SetValue(chip, chip.Ticks);
            typeof(Sh7095).GetField("_nextPeripheralEvent", flags)!.SetValue(chip, chip.Ticks);
            chip.AdvanceCycles(0);
            Assert.False(chip.WatchdogOverflowActive);
            Assert.True(new Sh7095.CpuBus(chip).NextEventCycle > chip.Ticks);
            chip.AdvanceCycles(0);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6136)] [InlineData(6170)] [InlineData(6186)] [InlineData(6194)] [InlineData(6208)]
    public void ExpiredActiveDeadlinesAreRejectedBeforeMutation(int offset)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            if (offset == 6136)
            {
                chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20);
                chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0x55); chip.Write8(0xfffffe04, 0x04);
            }
            else if (offset == 6170)
            {
                chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x10); chip.SetSerialReceiveInput(false);
            }
            else if (offset == 6186)
            {
                chip.SerialClockChanged = _ => { }; chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 1);
            }
            else
            {
                if (offset == 6208) chip.Write16(0xfffffe82, 0x5a40);
                chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            }
            chip.AdvanceCycles(2);
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            Assert.True(Sh7095.CanLoadContext(before));
            Assert.True(System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(before.AsSpan(offset)) > chip.Ticks);
            foreach (ulong invalidTime in new[] { chip.Ticks - 1, chip.Ticks })
            {
                byte[] invalid = (byte[])before.Clone();
                System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(invalid.AsSpan(offset), invalidTime);
                Assert.False(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
                byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
            }
        }
        finally { chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6100, -1)] [InlineData(6100, 8)] [InlineData(6104, -1)] [InlineData(6104, 2)]
    public void InvalidTimerRemaindersAreRejectedWithoutMutation(int offset, int value)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone();
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
            Assert.False(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] actual = new byte[before.Length]; chip.SaveContext(actual); Assert.Equal(before, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0x1000u, 0x1003u, 0u, 4, true)]
    [InlineData(0x1000u, 0x1003u, 0u, 2, false)]
    [InlineData(0x1002u, 0x1003u, 0u, 2, true)]
    [InlineData(0x1000u, 0x1003u, 0u, 1, false)]
    [InlineData(0x10a5u, 0x1000u, 0xffu, 1, true)]
    public void UbcAddressComparisonHonorsOperandSizeAndMask(uint address, uint expected, uint mask, int size, bool match)
    {
        var method = typeof(Sh7095).GetMethod("MatchBreakAddress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(match, method.Invoke(null, new object[] { address, expected, mask, size }));
    }

    [Theory]
    [InlineData(0x1234a5u, 0xffffa5a5u, 0u, 1, true)]
    [InlineData(0x1234a5a5u, 0xffffa5a5u, 0u, 2, true)]
    [InlineData(0x12345678u, 0x12345670u, 15u, 4, true)]
    [InlineData(0x12345678u, 0x12345670u, 0u, 4, false)]
    public void UbcDataComparisonHonorsWidthAndMask(uint data, uint expected, uint mask, int size, bool match)
    {
        var method = typeof(Sh7095).GetMethod("MatchBreakData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(match, method.Invoke(null, new object[] { data, expected, mask, size }));
    }

    [Theory]
    [InlineData(0x56, false, true, false, 2, true)] [InlineData(0x56, false, false, false, 2, false)]
    [InlineData(0x6a, false, false, true, 2, true)] [InlineData(0x6a, true, false, true, 2, false)]
    [InlineData(0xa5, true, false, false, 1, true)] [InlineData(0xa5, true, false, false, 4, false)]
    [InlineData(0, false, true, false, 2, false)] [InlineData(0xfc, true, true, true, 4, true)]
    public void UbcCycleComparisonRequiresEveryConfiguredGroup(ushort control, bool peripheral, bool instruction, bool write, int size, bool match)
    {
        var method = typeof(Sh7095).GetMethod("MatchBreakCycle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(match, method.Invoke(null, new object[] { control, peripheral, instruction, write, size }));
    }

    [Fact]
    public void UbcDefinedWordAndLongwordAccessesIgnoreProhibitedByteWrites()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            foreach (uint address in new uint[] { 0xffffff40, 0xffffff44, 0xffffff60, 0xffffff64, 0xffffff70, 0xffffff74 })
            {
                chip.Write32(address, 0x12345678); Assert.Equal(0x12345678u, chip.Read32(address));
                Assert.Equal(0x1234, chip.Read16(address)); Assert.Equal(0x5678, chip.Read16(address + 2));
                chip.Write8(address, 0xff); Assert.Equal(0x12345678u, chip.Read32(address));
            }
            foreach (uint address in new uint[] { 0xffffff48, 0xffffff68, 0xffffff78 })
            {
                int expected = address == 0xffffff78 ? 0x14 : 0x56;
                chip.Write16(address, 0x0056); Assert.Equal(expected, chip.Read16(address));
                chip.Write8(address + 1, 0xff); Assert.Equal(expected, chip.Read16(address));
            }
            chip.Reset(true); Assert.Equal(0x12345678u, chip.Read32(0xffffff40));
            chip.Reset(); Assert.Equal(0u, chip.Read32(0xffffff40)); Assert.Equal(0, chip.Read16(0xffffff48));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0xe2, 0xff)] [InlineData(0x60, 0xff)] [InlineData(0xe3, 0xf0)]
    [InlineData(0x61, 0)] [InlineData(0x69, 0)]
    [InlineData(0x62, 0x7f)] [InlineData(0x63, 0x7f)] [InlineData(0x64, 0x7f)]
    [InlineData(0x65, 0x7f)] [InlineData(0x66, 0x7f)] [InlineData(0x67, 0x7f)]
    [InlineData(0x68, 0x7f)] [InlineData(0xe4, 0x7f)] [InlineData(0xe5, 0x7f)]
    public void InterruptRegistersMaskReservedBitsAndKeepRepeatedEffectiveWritesStable(int offset, int expected)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            uint address = 0xfffffe00u + (uint)offset;
            chip.Write8(address, 0xff); Assert.Equal(expected, chip.Read8(address));
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            chip.Write8(address, 0xff);
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(-1)] [InlineData(1)]
    public void InvalidSaveBufferDoesNotMaterializeOrMutateTheChip(int difference)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a00ff); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(3);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            byte[] before = (byte[])io.Clone();
            ulong peripheralTicks = (ulong)typeof(Sh7095).GetField("_peripheralTicks", flags)!.GetValue(chip)!;
            int remainder = (int)typeof(Sh7095).GetField("_refreshRemainder", flags)!.GetValue(chip)!;
            byte[] invalid = Enumerable.Repeat((byte)0xa5, Sh7095.ContextSize + difference).ToArray();
            Assert.Throws<ArgumentException>(() => chip.SaveContext(invalid));
            Assert.Equal(before, io);
            Assert.Equal(peripheralTicks, (ulong)typeof(Sh7095).GetField("_peripheralTicks", flags)!.GetValue(chip)!);
            Assert.Equal(remainder, (int)typeof(Sh7095).GetField("_refreshRemainder", flags)!.GetValue(chip)!);
            Assert.All(invalid, value => Assert.Equal(0xa5, value));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    private sealed class ResetVectorBus : ISh2Bus
    {
        public byte Read8(uint address) => 0;
        public ushort Read16(uint address) => 0;
        public uint Read32(uint address) => address switch { 0 => 0x100, 4 => 0x2000, 8 => 0x300, 12 => 0x4000, _ => 0 };
        public void Write8(uint address, byte value) { }
        public void Write16(uint address, ushort value) { }
        public void Write32(uint address, uint value) { }
    }

    private sealed class DmaBus : ISh2Bus
    {
        public int CpuReads, DmaReads, Writes, Width;
        public int ReadWait, WriteWait;
        public int WaitStates(uint address, bool write) => write ? WriteWait : ReadWait;
        public Action? AfterDmaRead, AfterDmaWrite;
        public List<uint> ReadAddresses = [], WriteAddresses = [];
        public byte Read8(uint address) { CpuReads++; return 0; }
        public ushort Read16(uint address) { CpuReads++; return 0; }
        public uint Read32(uint address) { CpuReads++; return 0; }
        public byte ReadDma8(uint address) { DmaReads++; Width = 1; AfterDmaRead?.Invoke(); return 0x12; }
        public ushort ReadDma16(uint address) { DmaReads++; Width = 2; AfterDmaRead?.Invoke(); return 0x1234; }
        public uint ReadDma32(uint address) { DmaReads++; Width = 4; ReadAddresses.Add(address); AfterDmaRead?.Invoke(); return 0x12345678; }
        public void Write8(uint address, byte value) { Assert.Equal((byte)0x12, value); Writes++; AfterDmaWrite?.Invoke(); }
        public void Write16(uint address, ushort value) { Assert.Equal((ushort)0x1234, value); Writes++; AfterDmaWrite?.Invoke(); }
        public void Write32(uint address, uint value) { Assert.Equal(0x12345678u, value); WriteAddresses.Add(address); Writes++; AfterDmaWrite?.Invoke(); }
    }

    private sealed class Bus : ISh2Bus
    {
        public byte Read8(uint address) => 0; public ushort Read16(uint address) => 0; public uint Read32(uint address) => 0;
        public void Write8(uint address, byte value) { } public void Write16(uint address, ushort value) { } public void Write32(uint address, uint value) { }
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void NmiEdgesStatusContextAndCpuAcknowledgement(bool native)
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native;
            chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write32(0xffffffb0, 1);
            chip.Write16(0xfffffee0, 0xffff);
            Assert.Equal(0x8101, chip.Read16(0xfffffee0));
            chip.SetNmiInput(false); Assert.False(chip.Cpu.InterruptReady); // Rising selected.
            chip.Write16(0xfffffee0, 0); // Selection change creates no physical edge.
            Assert.False(chip.Cpu.InterruptReady);
            chip.SetNmiInput(true); Assert.False(chip.Cpu.InterruptReady);
            chip.SetNmiInput(false); Assert.True(chip.Cpu.InterruptReady);
            Assert.Equal(0, chip.Read16(0xfffffee0));
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            chip.Reset(); chip.LoadContext(saved);
            Assert.True(chip.Cpu.InterruptReady); Assert.Equal(0, chip.Read16(0xfffffee0));
            chip.Cpu.StatusRegister = 0xf0;
            chip.Execute(8);
            Assert.False(chip.Cpu.InterruptReady);
            Assert.Equal(0xf0u, chip.Cpu.StatusRegister & 0xf0u);
            Assert.Equal(3u, chip.Read32(0xffffffb0)); // CPU acknowledgement does not clear NMIF.
            chip.SetNmiInput(false); Assert.False(chip.Cpu.InterruptReady);
            chip.Write16(0xfffffee0, 0x0100); chip.SetNmiInput(true);
            Assert.True(chip.Cpu.InterruptReady);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6216, 2)] [InlineData(6217, 2)] [InlineData(6218, 1)] [InlineData(6218, 8)]
    public void InvalidNmiContextIsRejectedWithoutMutation(int offset, byte value)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone(); invalid[offset] = value;
            Assert.False(Sh7095.CanLoadContext(invalid));
            Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0u)] [InlineData(8u)] [InlineData(12u)]
    public void RefreshCoalescesOnLogicalBusAndRearmsOnFlagClear(uint refreshMode)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffffec, 0xa55a0000 | refreshMode);
            chip.Write32(0xfffffff8, 0xa55a0003); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(12);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var next = typeof(Sh7095).GetMethod("NextRefreshEvent", flags)!.CreateDelegate<Func<ulong, ulong>>(chip);
            Assert.Equal(chip.Ticks + int.MaxValue, next(ulong.MaxValue));
            chip.AdvanceCycles(101);
            Assert.Equal(1u, chip.Read32(0xfffffff4)); // 113 / 4 modulo 3.
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(1, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.RefreshRemainderOffset)));
            chip.Read32(0xfffffff0); chip.Write32(0xfffffff0, 0xa55a0008);
            Assert.Equal(chip.Ticks + 7, next(ulong.MaxValue));
            chip.AdvanceCycles(7); Assert.Equal(0x88u, chip.Read32(0xfffffff0));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void CoalescedRefreshKeepsItsCounterAndPhaseAcrossLargeIntervals()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe16, 3); // External FRT clock removes its periodic checkpoints.
            chip.Write32(0xfffffff8, 0xa55a0003); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(12);
            chip.AdvanceCycles(int.MaxValue); chip.AdvanceCycles(int.MaxValue);
            ulong elapsed = 12UL + 2UL * int.MaxValue;
            Assert.Equal((uint)(elapsed / 4 % 3), chip.Read32(0xfffffff4));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal((ushort)(elapsed % 4), System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.RefreshRemainderOffset)));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x24, 9)] [InlineData(0x64, 8)]
    public void SerialMultiprocessorBitIsLatchedAndRestoredInsideTheBit(byte mode, int mpPosition)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe00, mode); chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20);
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0x55); chip.Write8(0xfffffe04, 1);
            chip.AdvanceCycles(128); chip.Write8(0xfffffe04, 0x80); // Change MPBT without replacing TSR.
            chip.AdvanceCycles((mpPosition - 1) * 128 + 32);
            Assert.True(chip.SerialTransmitOutput); // MP=1 even though parity of 55 would be zero.
            byte[] during = new byte[Sh7095.ContextSize]; chip.SaveContext(during);
            chip.AdvanceCycles(256); byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.Reset(); chip.LoadContext(during); Assert.True(chip.SerialTransmitOutput);
            chip.AdvanceCycles(256); byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual);
            Assert.Equal(expected, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialMultiprocessorFilterPrecedesReceiveInterruptAndDma()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe00, 4); chip.Write8(0xfffffe60, 0x30);
            chip.Write8(0xfffffe02, 0x58); chip.Cpu.StatusRegister = 0;
            chip.ReceiveSerial(0x12, false);
            Assert.False(chip.SerialReceiveDmaRequest); Assert.False(chip.Cpu.InterruptReady);
            Assert.Equal(0, chip.Read8(0xfffffe05));
            chip.ReceiveSerial(0x34, true);
            Assert.True(chip.SerialReceiveDmaRequest); Assert.True(chip.Cpu.InterruptReady);
            Assert.Equal(0, chip.Read8(0xfffffe02) & 8);
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe04, 0x86);
            Assert.Equal(2, chip.Read8(0xfffffe04) & 2); // MPB read-only.
            chip.Write8(0xfffffe02, 0x58); chip.ReceiveSerial(0x56, false);
            Assert.False(chip.SerialReceiveDmaRequest); Assert.False(chip.Cpu.InterruptReady);
            Assert.Equal(0x34, chip.Read8(0xfffffe05)); Assert.Equal(2, chip.Read8(0xfffffe04) & 2);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x01234567u, 0x01234567u, 0u, true)]
    [InlineData(0xf9234567u, 0x01234567u, 0u, true)]
    [InlineData(0x01234566u, 0x01234567u, 0u, false)]
    [InlineData(0x01234566u, 0x01234567u, 1u, true)]
    [InlineData(0x05234567u, 0x01234567u, 0u, false)]
    [InlineData(0x05234567u, 0x01234567u, 0x04000000u, true)]
    public void ExternalBreakComparatorUsesOnlyPhysicalPinsAndExplicitMasks(uint address, uint expected, uint mask, bool matches)
    {
        var compare = typeof(Sh7095).GetMethod("MatchExternalBreakAddress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .CreateDelegate<Func<uint,uint,uint,bool>>();
        Assert.Equal(matches, compare(address, expected, mask));
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)]
    [InlineData(false, true)] [InlineData(true, true)]
    public void SleepInstructionStopsOnlyTheSelectedClockDomain(bool native, bool standby)
    {
        var chip = new Sh7095(new WatchdogExecutionBus { Opcode = 0x001b });
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write32(0xfffffff8, 0xa55a0003); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.Write8(0xfffffe91, standby ? (byte)0x80 : (byte)0);
            Assert.Equal(3, chip.Execute(3));
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
            Assert.Equal(standby ? Sh7095PowerState.Standby : Sh7095PowerState.Sleep, chip.PowerState);
            uint counter = chip.Read32(0xfffffff4);
            chip.AdvanceCycles(100);
            Assert.Equal(standby ? counter : 1u, chip.Read32(0xfffffff4));
            chip.Cpu.StatusRegister = 0; chip.SetExternalInterrupt(15, 70);
            Assert.Equal(standby ? Sh7095PowerState.Standby : Sh7095PowerState.Running, chip.PowerState);
            if (standby)
            {
                chip.SetNmiInput(false); chip.AdvanceCycles(256);
                byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
                chip.AdvanceCycles(256); byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
                Assert.Equal(Sh7095PowerState.Running, chip.PowerState); Assert.True(chip.Cpu.InterruptReady);
                chip.Reset(); chip.LoadContext(saved); chip.AdvanceCycles(256);
                byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
                Assert.Equal(counter, chip.Read32(0xfffffff4)); // BSC was not clocked during standby/stabilization.
            }
            chip.Reset(true); Assert.Equal(Sh7095PowerState.Running, chip.PowerState);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void StandbyDefersNmiForFiveEntryClocksAndThenUsesTheWatchdogCounter(bool native)
    {
        var chip = new Sh7095(new WatchdogExecutionBus { Opcode = 0x001b });
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write8(0xfffffe91, 0x80); chip.Execute(3); Assert.Equal(3UL, chip.Ticks);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
            chip.SetNmiInput(false); chip.AdvanceCycles(513);
            Assert.Equal(Sh7095PowerState.Stabilizing, chip.PowerState);
            Assert.Equal(255, chip.Read8(0xfffffe81));
            chip.AdvanceCycles(1); Assert.Equal(517UL, chip.Ticks);
            Assert.Equal(Sh7095PowerState.Running, chip.PowerState); Assert.Equal(0, chip.Read8(0xfffffe81));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void StandbyControlMasksReservedBitAndStopsOnlySelectedModules()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe60, 0x21); chip.Write8(0xfffffe63, 0x34); chip.Write8(0xfffffe67, 0x45);
            chip.Write8(0xfffffe02, 0x10); chip.ReceiveSerial(0x56);
            chip.Write8(0xfffffe91, 0x23);
            Assert.Equal(3, chip.Read8(0xfffffe91)); Assert.Equal(0x84, chip.Read8(0xfffffe04));
            Assert.Equal(0x21, chip.Read8(0xfffffe60)); Assert.Equal(0x34, chip.Read8(0xfffffe63)); Assert.Equal(0x45, chip.Read8(0xfffffe67));
            chip.AdvanceCycles(100); Assert.Equal(0, chip.Read16(0xfffffe12));
            chip.ReceiveSerial(0x78); Assert.Equal(0, chip.Read8(0xfffffe05));
            chip.Write8(0xfffffe91, 0); chip.AdvanceCycles(8); Assert.Equal(1, chip.Read16(0xfffffe12));
            chip.Write16(0xfffffe80, 0xa520); chip.Write8(0xfffffe91, 0x80);
            Assert.Equal(0, chip.Read8(0xfffffe91) & 0x80); // SBY cannot be set while WDT runs.
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, 1)] [InlineData(1, 2)] [InlineData(1, 4)]
    [InlineData(2, 1)] [InlineData(2, 2)] [InlineData(2, 4)]
    [InlineData(4, 1)] [InlineData(4, 2)] [InlineData(4, 4)]
    public void PhysicalOrdinaryBusSplitsOperandsAndCommitsOnlyAtTheDataEdge(int width, int length)
    {
        var bus = new PhysicalTestBus(width); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear(); bus.WaitQueries = 0;
            ulong start = chip.Ticks;
            uint read = length == 1 ? chip.Read8(0x20000100) : length == 2 ? chip.Read16(0x20000100) : chip.Read32(0x20000100);
            Assert.Equal(length == 1 ? 0u : length == 2 ? 0x0001u : 0x00010203u, read);
            int beats = (length + width - 1) / width;
            Assert.Equal(start + (ulong)(2 * beats), chip.Ticks); Assert.Equal(beats, bus.Beats.Count);
            foreach (var beat in bus.Beats) Assert.Equal(width, beat.Cycle.Width);
            Assert.Equal(0, bus.WaitQueries);
            bus.Beats.Clear(); start = chip.Ticks;
            if (length == 1) chip.Write8(0x20000100, 0xab);
            else if (length == 2) chip.Write16(0x20000100, 0xabcd);
            else chip.Write32(0x20000100, 0xabcdef12);
            Assert.Equal(start + 1UL + (ulong)(2 * beats), chip.Ticks); // Read-to-write turnaround, even IW=0.
            Assert.Equal(0xab, bus.Memory[0x100]);
            if (length >= 2) Assert.Equal(0xcd, bus.Memory[0x101]);
            if (length == 4) { Assert.Equal(0xef, bus.Memory[0x102]); Assert.Equal(0x12, bus.Memory[0x103]); }
            Assert.Equal(beats, bus.Beats.Count);
            Assert.All(bus.Beats, b => Assert.True(b.At > b.Cycle.StartCycle));
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0, 0, 4)] [InlineData(1, 3, 12)] [InlineData(2, 3, 14)] [InlineData(3, 3, 22)]
    public void PhysicalWaitsAreCountedOnceAndDisabledWhenWcrDisablesWait(int code, int extra, int expected)
    {
        var bus = new PhysicalTestBus(2) { Waits = extra }; var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000u | (uint)code); bus.Beats.Clear(); bus.WaitQueries = 0;
            ulong start = chip.Ticks; chip.Read32(0x20000100);
            Assert.Equal(start + (ulong)expected, chip.Ticks);
            Assert.Equal(code == 0 ? 0 : 2, bus.WaitQueries);
            Assert.Equal(0, chip.WaitStates(0x20000100, false)); // No second charge through the logical CPU API.
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalBusOwnershipIsHeldAcrossSplitOperands()
    {
        var bus = new PhysicalTestBus(1); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear(); bus.WaitQueries = 0;
            ulong start = chip.Ticks;
            bus.Transferred = () => { bus.Transferred = null; bus.HeldUntil = chip.Ticks + 100; };
            chip.Read32(0x20000100);
            Assert.Equal(start + 8, chip.Ticks); // No grant boundary within one split operand.
            chip.Read8(0x20000110);
            Assert.Equal(start + 104, chip.Ticks); // Wait for external owner, then one two-clock beat.
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalSplitTransferResumesWithoutRepeatingCompletedBeats(bool write)
    {
        var bus = new PhysicalTestBus(1); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            byte[] saved = new byte[Sh7095.ContextSize]; byte[]? memory = null;
            bus.ClockAdvanced = () =>
            {
                if (bus.Beats.Count != 1) return;
                bus.ClockAdvanced = null; chip.SaveContext(saved); memory = (byte[])bus.Memory.Clone();
            };
            uint result = 0;
            if (write) chip.Write32(0x20000100, 0xabcdef12); else result = chip.Read32(0x20000100);
            Assert.NotNull(memory); Assert.True(Sh7095.CanLoadContext(saved));
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            byte[] expectedMemory = (byte[])bus.Memory.Clone();
            chip.LoadContext(saved); memory!.CopyTo(bus.Memory, 0); bus.Beats.Clear();
            if (write) chip.Write32(0x20000100, 0xabcdef12); else Assert.Equal(result, chip.Read32(0x20000100));
            Assert.Equal(3, bus.Beats.Count); Assert.Equal(0x101u, bus.Beats[0].Cycle.Address);
            Assert.Equal(expectedMemory, bus.Memory);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; bus.ClockAdvanced = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0, 255)] [InlineData(1, 255)] [InlineData(2, 255)] [InlineData(3, 4)]
    [InlineData(9, 4)] [InlineData(76, 2)] [InlineData(77, 2)]
    public void InvalidPhysicalBusContextIsRejectedWithoutMutation(int field, byte value)
    {
        var bus = new PhysicalTestBus(1); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone(); invalid[6236 + field] = value;
            Assert.False(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] after = new byte[Sh7095.ContextSize]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0, 0x0000, "Ordinary")] [InlineData(0, 0x0800, "BurstRom")]
    [InlineData(1, 0x0005, "Ordinary")] [InlineData(2, 0x0001, "Ordinary")]
    [InlineData(2, 0x0004, "Sdram")] [InlineData(2, 0x0005, "Sdram")]
    [InlineData(3, 0x0000, "Ordinary")] [InlineData(3, 0x0001, "Sdram")]
    [InlineData(3, 0x0002, "Dram")] [InlineData(3, 0x0003, "PseudoSram")]
    [InlineData(3, 0x0004, "Ordinary")] [InlineData(3, 0x0005, "Sdram")]
    public void PhysicalMemorySelectionMatchesBcr1Table(int area, ushort control, string expected)
    {
        var decode = typeof(Sh7095).GetMethod("DecodeBusMemory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .CreateDelegate<Func<int, ushort, Sh7095BscMemory>>();
        Assert.Equal(expected, decode(area, control).ToString());
    }

    [Theory]
    [InlineData(0, 0, 0, 0, 1, 1)] [InlineData(0, 0, 0, 0, 2, 2)] [InlineData(0, 0, 0, 0, 4, 4)]
    [InlineData(1, 0, 4, 0, 4, 1)] [InlineData(1, 0, 8, 0, 4, 2)] [InlineData(1, 0, 12, 0, 4, 4)]
    [InlineData(2, 4, 0, 0, 4, 2)] [InlineData(2, 4, 0, 64, 4, 4)]
    [InlineData(3, 2, 0, 0, 4, 2)] [InlineData(3, 3, 0, 64, 4, 4)]
    public void PhysicalWidthUsesModePinsBcr2OrMcrAsSpecified(int area, ushort bcr1, ushort bcr2, ushort mcr, int pins, int expected)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var memory = typeof(Sh7095).GetMethod("DecodeBusMemory", flags)!.CreateDelegate<Func<int, ushort, Sh7095BscMemory>>();
        var width = typeof(Sh7095).GetMethod("DecodeBusWidth", flags)!.CreateDelegate<Func<int, Sh7095BscMemory, ushort, ushort, int, int>>();
        Assert.Equal(expected, width(area, memory(area, bcr1), bcr2, mcr, pins));
    }


    [Theory]
    [InlineData(2, 0x0000, 0x0000, 0, 6)] [InlineData(2, 0x0400, 0x0000, 0, 5)]
    [InlineData(2, 0x8000, 0x0000, 0, 7)] [InlineData(2, 0x4000, 0x0000, 0, 8)]
    [InlineData(2, 0x0000, 0x0040, 2, 12)]
    [InlineData(3, 0x0000, 0x0000, 0, 6)] [InlineData(3, 0x0400, 0x0000, 0, 5)]
    [InlineData(3, 0x0000, 0x0040, 2, 12)]
    public void PhysicalDramAndPseudoSramUseTheirDocumentedColumnCycles(ushort mode, ushort mcr, ushort wcr, int extra, int clocks)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0000u | mode); chip.Write32(0xffffffec, 0xa55a0000u | mcr);
            chip.Write32(0xffffffe8, 0xa55a0000u | wcr); bus.Beats.Clear(); bus.WaitQueries = 0; bus.Waits = extra;
            ulong start = chip.Ticks; Assert.Equal(0x00010203u, chip.Read32(0x26000100));
            Assert.Equal(start + (ulong)clocks, chip.Ticks); Assert.Equal(2, bus.Beats.Count);
            Assert.All(bus.Beats, b => Assert.Equal(2, b.Cycle.Width)); // MCR.SZ overrides BCR2.
            Assert.Equal(extra == 0 ? 0 : 2, bus.WaitQueries);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalDramRasDownReusesRowsAndPrechargesOnRowChange()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0002); chip.Write32(0xffffffec, 0xa55a0640); chip.Write32(0xffffffe8, 0xa55a0000);
            ulong start = chip.Ticks; chip.Read32(0x26000100); Assert.Equal(start + 3, chip.Ticks);
            start = chip.Ticks; chip.Read32(0x26000104); Assert.Equal(start + 2, chip.Ticks);
            start = chip.Ticks; chip.Read32(0x26000300); Assert.Equal(start + 4, chip.Ticks);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0, 3, 3)] [InlineData(1, 4, 3)] [InlineData(2, 5, 3)] [InlineData(3, 6, 3)]
    public void PhysicalSdramSingleReadKeepsDiscardedBurstCyclesAndRecovery(int casCode, int firstClocks, int tailClocks)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0040);
            chip.Write32(0xffffffe8, 0xa55a0000u | (uint)casCode << 6); bus.Waits = 123; bus.WaitQueries = 0; bus.Beats.Clear();
            ulong start = chip.Ticks; Assert.Equal(0x00010203u, chip.Read32(0x26000100));
            Assert.Equal(start + (ulong)firstClocks, chip.Ticks); Assert.Single(bus.Beats); Assert.Equal(0, bus.WaitQueries);
            chip.AdvanceCycles(tailClocks); Assert.Single(bus.Beats); // Empty data cycles perform no additional memory read.
            start = chip.Ticks; chip.Read32(0x26000104);
            Assert.Equal(start + (ulong)(firstClocks + (casCode == 0 ? 1 : 0)), chip.Ticks);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalSdramActiveBanksDistinguishSameRowDifferentRowAndOtherBank()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0240); chip.Write32(0xffffffe8, 0xa55a0040);
            ulong start = chip.Ticks; chip.Read32(0x26000100); Assert.Equal(start + 4, chip.Ticks); chip.AdvanceCycles(3);
            start = chip.Ticks; chip.Read32(0x26000104); Assert.Equal(start + 3, chip.Ticks); chip.AdvanceCycles(3);
            start = chip.Ticks; chip.Read32(0x26000500); Assert.Equal(start + 5, chip.Ticks); chip.AdvanceCycles(3);
            start = chip.Ticks; chip.Read32(0x26200100); Assert.Equal(start + 4, chip.Ticks);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalSdramRecoveryOfOneBankDoesNotDelayAnotherBank()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0040); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0x26000100, 0x12345678);
            ulong start = chip.Ticks; chip.Read32(0x26200100); Assert.Equal(start + 3, chip.Ticks);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalSdramDiscardPhaseRestoresWithoutReplayingAlreadyDeliveredData()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0040); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Read32(0x26000100); byte[] pending = new byte[Sh7095.ContextSize]; chip.SaveContext(pending);
            Assert.True(Sh7095.CanLoadContext(pending)); chip.AdvanceCycles(3);
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(pending); bus.Beats.Clear(); chip.AdvanceCycles(3);
            Assert.Empty(bus.Beats); byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
            chip.Read32(0x26000100); Assert.Single(bus.Beats); // A later CPU read is a new transaction.
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalSdramSplitWriteRestoresItsAutoPrechargeWait()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0000); chip.Write32(0xffffffe8, 0xa55a0000);
            byte[] pending = new byte[Sh7095.ContextSize]; byte[]? memory = null; bus.Beats.Clear(); ulong start = chip.Ticks;
            bus.ClockAdvanced = () =>
            {
                if (bus.Beats.Count != 1) return;
                bus.ClockAdvanced = null; chip.SaveContext(pending); memory = (byte[])bus.Memory.Clone();
            };
            chip.Write32(0x26000100, 0xabcdef12); Assert.Equal(start + 7, chip.Ticks); Assert.NotNull(memory);
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(pending); memory!.CopyTo(bus.Memory, 0); bus.Beats.Clear(); chip.Write32(0x26000100, 0xabcdef12);
            Assert.Single(bus.Beats); Assert.Equal(0x06000102u, bus.Beats[0].Cycle.Address);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; bus.ClockAdvanced = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0, 0xffff8426u, 0x213u)]
    [InlineData(0x40, 0xffff8848u, 0x212u)]
    public void PhysicalSdramModeRegisterUsesAddressInsteadOfCpuData(int size, uint address, uint mode)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0005); chip.Write32(0xffffffec, 0xa55a0000u | (uint)size);
            bus.Beats.Clear(); ulong start = chip.Ticks;
            chip.Write16(address, 0xffff);
            var beat = Assert.Single(bus.Beats);
            Assert.Equal(Sh7095BusCycleType.SdramModeSet, beat.Cycle.Type);
            Assert.Equal(mode, beat.Cycle.Data); Assert.Equal(12, beat.Cycle.SelectedAreas);
            Assert.Equal(start + 2, chip.Ticks);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalRefreshWaitsForBusGrantAndKeepsCompareFlagIndependent()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0048);
            chip.Write32(0xfffffff8, 0xa55a0008); chip.Write32(0xfffffff0, 0xa55a0008);
            bus.Beats.Clear(); ulong start = chip.Ticks; bus.HeldUntil = start + 40;
            chip.AdvanceCycles(32); Assert.True(chip.RefreshPending); Assert.Empty(bus.Beats);
            chip.AdvanceCycles(8); Assert.False(chip.RefreshPending); Assert.Empty(bus.Beats);
            chip.AdvanceCycles(2);
            var beat = Assert.Single(bus.Beats); Assert.Equal(Sh7095BusCycleType.Refresh, beat.Cycle.Type);
            Assert.Equal(8, beat.Cycle.SelectedAreas); Assert.Equal(start + 42, beat.At);
            Assert.NotEqual(0u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void PhysicalRefreshRestoresWaitingPrechargeAndCommandPhases(int elapsed)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0048);
            chip.Write32(0xfffffff8, 0xa55a0008); chip.Write32(0xfffffff0, 0xa55a0008);
            ulong start = chip.Ticks; bus.HeldUntil = start + 40;
            chip.AdvanceCycles(39 + elapsed);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            bus.Beats.Clear(); chip.AdvanceCycles(5);
            var expectedBeats = bus.Beats.ToArray(); byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(state); bus.Beats.Clear(); chip.AdvanceCycles(5);
            Assert.Equal(expectedBeats, bus.Beats.ToArray());
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalSelfRefreshSurvivesManualResetAndExitsByCommand()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0005); chip.Write32(0xffffffec, 0xa55a004c);
            bus.Beats.Clear(); chip.AdvanceCycles(2);
            Assert.Equal(Sh7095BusCycleType.SelfRefreshEnter, Assert.Single(bus.Beats).Cycle.Type);
            chip.Reset(Sh7095ResetType.Manual); bus.Beats.Clear(); chip.AdvanceCycles(2); Assert.Empty(bus.Beats);
            chip.Write32(0xffffffec, 0xa55a0048); chip.AdvanceCycles(1);
            Assert.Equal(Sh7095BusCycleType.SelfRefreshExit, Assert.Single(bus.Beats).Cycle.Type);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalRefreshKeepsARequestArrivingDuringItsCommand()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0048);
            chip.Write32(0xfffffff8, 0xa55a0001); chip.Write32(0xfffffff0, 0xa55a0008);
            bus.Beats.Clear(); chip.AdvanceCycles(4); Assert.False(chip.RefreshPending);
            chip.Write32(0xfffffff4, 0xa55a0000); chip.AdvanceCycles(4);
            Assert.True(chip.RefreshPending); // The next compare is a distinct, unacknowledged request.
            Assert.Single(bus.Beats);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalCompletedReadReplyRestoresWithoutRepeatingTheMemoryEffect()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            byte[] state = new byte[Sh7095.ContextSize]; bool captured = false; bus.Beats.Clear();
            bus.ClockAdvanced = () =>
            {
                if (bus.Beats.Count != 1) return;
                bus.ClockAdvanced = null; chip.SaveContext(state); captured = true;
            };
            uint expected = chip.Read32(0x20000100); Assert.True(captured); Assert.True(Sh7095.CanLoadContext(state));
            chip.LoadContext(state); bus.Beats.Clear(); Assert.Equal(expected, chip.Read32(0x20000100)); Assert.Empty(bus.Beats);
        }
        finally { bus.Clock = null; bus.ClockAdvanced = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, true)] [InlineData(2, true)] [InlineData(4, true)]
    [InlineData(1, false)] [InlineData(2, false)] [InlineData(4, false)]
    public void PhysicalResetCallbackCompletesManualOperandButPowerOnAbortsRemainingBeats(int width, bool manual)
    {
        var bus = new PhysicalTestBus(width); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            bus.Beats.Clear();
            bus.Transferred = () =>
            {
                bus.Transferred = null;
                chip.Reset(manual ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);
            };
            Assert.Throws<InvalidOperationException>(() => chip.Write32(0x20000100, 0xabcdef12));
            var writes = bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DataWrite).ToArray();
            Assert.Equal(manual ? 4 / width : 1, writes.Length);
            Assert.Equal(manual ? new byte[] { 0xab, 0xcd, 0xef, 0x12 }
                : width == 1 ? new byte[] { 0xab, 1, 2, 3 }
                : width == 2 ? new byte[] { 0xab, 0xcd, 2, 3 }
                : new byte[] { 0xab, 0xcd, 0xef, 0x12 }, bus.Memory[0x100..0x104]);
            Assert.Contains(bus.Beats, b => b.Cycle.Type == Sh7095BusCycleType.DataRead); // Reset vectors after unwinding the callback.
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalManualResetPendingAtSplitOperandSurvivesRestore()
    {
        var bus = new PhysicalTestBus(1); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            byte[] state = new byte[Sh7095.ContextSize]; byte[]? memory = null; bus.Beats.Clear();
            bus.Transferred = () => { bus.Transferred = null; chip.Reset(Sh7095ResetType.Manual); };
            bus.ClockAdvanced = () =>
            {
                if (bus.Beats.Count != 1) return;
                bus.ClockAdvanced = null; chip.SaveContext(state); memory = (byte[])bus.Memory.Clone();
            };
            Assert.Throws<InvalidOperationException>(() => chip.Write32(0x20000100, 0xabcdef12));
            Assert.NotNull(memory); Assert.True(Sh7095.CanLoadContext(state));
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(state); memory!.CopyTo(bus.Memory, 0); bus.Beats.Clear();
            Assert.Throws<InvalidOperationException>(() => chip.Write32(0x20000100, 0xabcdef12));
            Assert.Equal(3, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DataWrite));
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; bus.Transferred = bus.ClockAdvanced = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalManualResetDiscardsTheOldInterpreterOrNativeCpuFrame(bool native)
    {
        var bus = new PhysicalTestBus(1); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            // Manual reset PC/SP, independent of the instruction under test.
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bus.Memory.AsSpan(8), 0x180);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bus.Memory.AsSpan(12), 0x300);
            chip.Write16(0xc0000100, 0x0009); chip.Write16(0xc0000102, 0x2102); // NOP; MOV.L R0,@R1
            chip.Cpu.ProgramCounter = 0xc0000100; chip.Cpu.R[0] = 0xabcdef12; chip.Cpu.R[1] = 0x20000200;
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Execute(1); Assert.Equal(0xc0000102u, chip.Cpu.ProgramCounter);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
            bus.Beats.Clear();
            bus.Transferred = () =>
            {
                if (bus.Beats[^1].Cycle.Type != Sh7095BusCycleType.DataWrite) return;
                bus.Transferred = null; chip.Reset(Sh7095ResetType.Manual);
            };
            chip.Execute(1);
            Assert.Equal(4, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DataWrite));
            Assert.Equal(new byte[] { 0xab, 0xcd, 0xef, 0x12 }, bus.Memory[0x200..0x204]);
            Assert.Equal(0x180u, chip.Cpu.ProgramCounter); Assert.Equal(0x300u, chip.Cpu.R[15]);
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalSelfRefreshIsPreservedAcrossStandbyAndWakeup(bool native)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write16(0xc0000100, 0x001b); chip.Cpu.ProgramCounter = 0xc0000100;
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write32(0xffffffe0, 0xa55a0005); chip.Write32(0xffffffec, 0xa55a004c); chip.AdvanceCycles(2);
            chip.Write8(0xfffffe91, 0x80); bus.Beats.Clear(); chip.Execute(3);
            Assert.Equal(Sh7095PowerState.Standby, chip.PowerState);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
            chip.AdvanceCycles(64); Assert.Empty(bus.Beats);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            chip.SetNmiInput(false); chip.AdvanceCycles(512);
            Assert.Equal(Sh7095PowerState.Running, chip.PowerState); Assert.Empty(bus.Beats);
            chip.Write32(0xffffffec, 0xa55a0048); chip.AdvanceCycles(1);
            Assert.Equal(Sh7095BusCycleType.SelfRefreshExit, Assert.Single(bus.Beats).Cycle.Type);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, 0)] [InlineData(4, 2)] [InlineData(94, 1)] [InlineData(176, 2)] [InlineData(177, 3)]
    public void PhysicalCommandRejectsInconsistentRestoredMemoryAndControl(int field, byte value)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0048);
            chip.Write32(0xfffffff8, 0xa55a0008); chip.Write32(0xfffffff0, 0xa55a0008);
            bus.HeldUntil = chip.Ticks + 40; chip.AdvanceCycles(39);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            byte[] malformed = (byte[])state.Clone();
            malformed[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.PhysicalBusOffset + field] = value;
            Assert.False(Sh7095.CanLoadContext(malformed)); Assert.Throws<ArgumentException>(() => chip.LoadContext(malformed));
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(state, actual);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, false)] [InlineData(2, false)] [InlineData(4, false)]
    [InlineData(1, true)] [InlineData(2, true)] [InlineData(4, true)]
    public void PhysicalCpuWriteChargesBscCyclesOnceInInterpreterAndNative(int width, bool native)
    {
        var bus = new PhysicalTestBus(width); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write16(0xc0000100, 0x2102); // MOV.L R0,@R1
            chip.Cpu.ProgramCounter = 0xc0000100; chip.Cpu.R[0] = 0xabcdef12; chip.Cpu.R[1] = 0x20000200;
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            bus.Beats.Clear(); ulong start = chip.Ticks;
            Assert.Equal(1 + 8 / width, chip.Execute(1)); Assert.Equal(start + (ulong)(1 + 8 / width), chip.Ticks);
            Assert.Equal(4 / width, bus.Beats.Count);
            for (int i = 1; i < bus.Beats.Count; i++) Assert.Equal(2UL, bus.Beats[i].At - bus.Beats[i - 1].At);
            Assert.Equal(new byte[] { 0xab, 0xcd, 0xef, 0x12 }, bus.Memory[0x200..0x204]);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalSdramDiscardPhaseKeepsItsRemainingClocksDuringStandbyAndRestore()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            bus.Memory[0x100] = 0; bus.Memory[0x101] = 0x1b; // SLEEP fetched from 16-bit SDRAM.
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0000); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write8(0xfffffe91, 0x80); chip.Cpu.ProgramCounter = 0x26000100; chip.Cpu.UseCompiledBlocks = false;
            chip.Execute(1); Assert.Equal(Sh7095PowerState.Standby, chip.PowerState);
            const int physical = global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.PhysicalBusOffset;
            byte[] entry = new byte[Sh7095.ContextSize]; chip.SaveContext(entry);
            Assert.Equal((byte)Sh7095BscPhase.Discarding, entry[physical]);
            ulong remaining = System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(entry.AsSpan(physical + 56)) - chip.Ticks;
            Assert.InRange(remaining, 1UL, 7UL); bus.Beats.Clear(); chip.AdvanceCycles(64);
            byte[] stopped = new byte[Sh7095.ContextSize]; chip.SaveContext(stopped); Assert.True(Sh7095.CanLoadContext(stopped));
            Assert.Equal(remaining, System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(stopped.AsSpan(physical + 56)) - chip.Ticks);
            Assert.Empty(bus.Beats);
            chip.SetNmiInput(false); chip.AdvanceCycles(512);
            Assert.Equal(Sh7095PowerState.Running, chip.PowerState); Assert.Empty(bus.Beats);
            chip.AdvanceCycles((int)remaining); Assert.Empty(bus.Beats);
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(stopped); chip.SetNmiInput(false); chip.AdvanceCycles(512 + (int)remaining);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalSdramBankRecoveryKeepsItsRemainingClocksDuringStandby(bool native)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write16(0xc0000100, 0x001b); chip.Cpu.ProgramCounter = 0xc0000100;
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native; chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55aa040); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write8(0xfffffe91, 0x80); chip.Write32(0x26000100, 0xabcdef12); chip.Execute(3);
            Assert.Equal(Sh7095PowerState.Standby, chip.PowerState);
            if (native) Assert.True(chip.Cpu.FullNativeInstructions > 0);
            const int ready = global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.PhysicalBusOffset + 128;
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(chip.Ticks + 1, System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(state.AsSpan(ready)));
            chip.AdvanceCycles(64); chip.SetNmiInput(false); chip.AdvanceCycles(512);
            chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            Assert.Equal(chip.Ticks + 1, System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(state.AsSpan(ready)));
            ulong start = chip.Ticks; Assert.Equal(0xabcdef12u, chip.Read32(0x26000100)); Assert.Equal(start + 4, chip.Ticks);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, 0, false)] [InlineData(4, 600, false)] [InlineData(4, 600, true)]
    public void PhysicalManualWatchdogPulseStartsAtOverflowWhileBusCompletionAndRestoreAreDeferred(int width, int waits, bool afterPulse)
    {
        var bus = new PhysicalTestBus(width); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bus.Memory.AsSpan(8), 0x180);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bus.Memory.AsSpan(12), 0x300);
            chip.Write32(0xffffffe8, waits == 0 ? 0xa55a0000u : 0xa55a0001u); bus.Waits = waits;
            chip.Write16(0xfffffe82, 0x5a60); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            ulong start = chip.Ticks; var pulses = new List<(bool Active, ulong At)>();
            chip.WatchdogOverflowChanged = active => pulses.Add((active, chip.Ticks));
            byte[] state = new byte[Sh7095.ContextSize]; byte[]? memory = null;
            bus.ClockAdvanced = () =>
            {
                if (afterPulse ? chip.Ticks < start + 514 : !chip.WatchdogInternalResetActive) return;
                bus.ClockAdvanced = null; chip.SaveContext(state); memory = (byte[])bus.Memory.Clone();
            };
            Assert.Throws<InvalidOperationException>(() => chip.Write32(0x20000200, 0xabcdef12));
            Assert.NotNull(memory); Assert.True(Sh7095.CanLoadContext(state));
            chip.AdvanceCycles((int)(chip.Ticks < start + 514 ? start + 514 - chip.Ticks : 0));
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            Assert.Equal(new[] { (true, start + 2), (false, start + 130) }, pulses.ToArray());
            Assert.False(chip.WatchdogInternalResetActive); Assert.Equal(0x180u, chip.Cpu.ProgramCounter);
            Assert.Equal(new byte[] { 0xab, 0xcd, 0xef, 0x12 }, bus.Memory[0x200..0x204]);
            chip.LoadContext(state); memory!.CopyTo(bus.Memory, 0); pulses.Clear();
            Assert.Throws<InvalidOperationException>(() => chip.Write32(0x20000200, 0xabcdef12));
            chip.AdvanceCycles((int)(chip.Ticks < start + 514 ? start + 514 - chip.Ticks : 0));
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
            Assert.Equal(afterPulse ? Array.Empty<(bool, ulong)>() : new[] { (false, start + 130) }, pulses.ToArray());
        }
        finally { bus.Clock = null; bus.ClockAdvanced = null; chip.WatchdogOverflowChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalManualWatchdogResetKeepsAnUnacceptedRefreshPendingWithoutStartingIt()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0048);
            chip.Write32(0xfffffff8, 0xa55a0001); chip.Write32(0xfffffff0, 0xa55a0008);
            bus.Beats.Clear(); bus.HeldUntil = chip.Ticks + 1000; chip.AdvanceCycles(4); Assert.True(chip.RefreshPending);
            chip.Write16(0xfffffe82, 0x5a60); chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(2); Assert.True(chip.WatchdogInternalResetActive);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            const int physical = global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.PhysicalBusOffset;
            Assert.Equal((byte)Sh7095BscPhase.Idle, state[physical]);
            chip.AdvanceCycles(256); chip.SaveContext(state);
            Assert.Equal((byte)Sh7095BscPhase.Idle, state[physical]); Assert.True(chip.RefreshPending); Assert.Empty(bus.Beats);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false, 1, 22)] [InlineData(false, true, 1, 2)]
    [InlineData(false, true, 2, 22)] [InlineData(true, false, 1, 22)] [InlineData(true, true, 1, 22)]
    public void PhysicalBusSharingUsesMasterSlaveAndPartialAreaSelection(bool slave, bool partial, int area, int clocks)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, slave); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, partial ? 0xa55a0400u : 0xa55a0000u); chip.Write32(0xffffffe8, 0xa55a0000);
            bus.Beats.Clear(); ulong start = chip.Ticks; bus.HeldUntil = start + 20;
            Assert.Equal(0x00010203u, chip.Read32(0x20000100u | (uint)area << 25));
            Assert.Equal(start + (ulong)clocks, chip.Ticks); Assert.Single(bus.Beats);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, 17)] [InlineData(2, 9)] [InlineData(4, 5)]
    public void PhysicalDmaSeparatesBusReadsAndWritesAndUsesBscTiming(int width, int clocks)
    {
        var bus = new PhysicalTestBus(width); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1);
            ulong start = chip.Ticks; chip.AdvanceCycles(clocks - 1);
            Assert.Equal(1u, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffff8c) & 2);
            chip.AdvanceCycles(1); Assert.Equal(start + (ulong)clocks, chip.Ticks);
            Assert.Equal(0u, chip.Read32(0xffffff88)); Assert.Equal(2u, chip.Read32(0xffffff8c) & 2);
            Assert.Equal(4 / width, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DmaRead));
            Assert.Equal(4 / width, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite));
            Assert.Equal(new byte[] { 0, 1, 2, 3 }, bus.Memory[0x300..0x304]);
            Assert.True(bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DmaRead).Max(b => b.At)
                < bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite).Min(b => b.At));
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void PhysicalSixteenByteDmaReadsFourWordsAndWritesOnlyTcrWords(int count)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, (uint)count); chip.Write32(0xffffff8c, 0x4e01); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(40);
            int reads = ((count + 3) / 4) * 4;
            Assert.Equal(Enumerable.Range(0, reads).Select(i => 0x100u + (uint)i * 4), bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DmaRead).Select(b => b.Cycle.Address));
            Assert.Equal(Enumerable.Range(0, count).Select(i => 0x300u + (uint)i * 4), bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite).Select(b => b.Cycle.Address));
            Assert.Equal(0u, chip.Read32(0xffffff88)); Assert.Equal(2u, chip.Read32(0xffffff8c) & 2);
            Assert.Equal(0x20000100u + (uint)reads * 4, chip.Read32(0xffffff80));
            Assert.Equal(0x20000300u + (uint)count * 4, chip.Read32(0xffffff84));
            Assert.Equal(bus.Memory[0x100..(0x100 + count * 4)], bus.Memory[0x300..(0x300 + count * 4)]);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2, 1, 1)] [InlineData(2, 1, 3)]
    [InlineData(3, 5, 3)] [InlineData(3, 5, 12)] [InlineData(3, 5, 20)]
    public void PhysicalDmaRestoresReadingAndWritingWithoutReplayingCompletedBusEffects(int sizeCode, int count, int captureAt)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, (uint)count); chip.Write32(0xffffff8c, (uint)(0x5201 | sizeCode << 10)); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(captureAt);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            byte[] memory = (byte[])bus.Memory.Clone(); bus.Beats.Clear(); chip.AdvanceCycles(40);
            var future = bus.Beats.ToArray(); byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            byte[] expectedMemory = (byte[])bus.Memory.Clone();
            chip.LoadContext(state); memory.CopyTo(bus.Memory, 0); bus.Beats.Clear(); chip.AdvanceCycles(40);
            Assert.Equal(future, bus.Beats.ToArray()); Assert.Equal(expectedMemory, bus.Memory);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalDmaPreservesInternalSciPhasesAndTheirContext(bool transmit)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); chip.Write8(0xfffffe02, transmit ? (byte)0xa0 : (byte)0x50);
            if (!transmit) chip.ReceiveSerial(0xab);
            chip.Write8(0xfffffe71, transmit ? (byte)2 : (byte)1);
            chip.Write32(0xffffff80, transmit ? 0x200001abu : 0xfffffe05u);
            chip.Write32(0xffffff84, transmit ? 0xfffffe03u : 0x20000300u);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0045); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(transmit ? 2 : 0);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            byte[] memory = (byte[])bus.Memory.Clone(); bus.Beats.Clear(); chip.AdvanceCycles(10);
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected); var future = bus.Beats.ToArray();
            Assert.Equal(0u, chip.Read32(0xffffff88));
            if (transmit) Assert.Equal(0xab, chip.Read8(0xfffffe03)); else Assert.Equal(0xab, bus.Memory[0x300]);
            chip.LoadContext(state); memory.CopyTo(bus.Memory, 0); bus.Beats.Clear(); chip.AdvanceCycles(10);
            Assert.Equal(future, bus.Beats.ToArray());
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, false, false)] [InlineData(4, false, false)]
    [InlineData(1, true, false)] [InlineData(4, true, false)]
    [InlineData(1, false, true)] [InlineData(4, false, true)]
    [InlineData(1, true, true)] [InlineData(4, true, true)]
    public void PhysicalDmaForcedStopEndsTheCurrentBeatWithoutCountingPartialWords(int width, bool write, bool channelOnly)
    {
        var bus = new PhysicalTestBus(width); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            new byte[] { 0xab, 0xcd, 0xef, 0x12 }.CopyTo(bus.Memory, 0x100);
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1);
            bus.Transferred = () =>
            {
                if (bus.Beats[^1].Cycle.Type != (write ? Sh7095BusCycleType.DmaWrite : Sh7095BusCycleType.DmaRead)) return;
                bus.Transferred = null;
                if (channelOnly) chip.Write32(0xffffff8c, 0x5a00); else chip.Write32(0xffffffb0, 0);
            };
            chip.AdvanceCycles(40);
            bool delivered = write && width == 4;
            Assert.Equal(write ? 4 / width : 1, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DmaRead));
            Assert.Equal(write ? 1 : 0, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite));
            Assert.Equal(delivered ? 1u : 2u, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffff8c) & 2);
            Assert.Equal(delivered ? 0x20000104u : 0x20000100u, chip.Read32(0xffffff80));
            Assert.Equal(delivered ? 0x20000304u : 0x20000300u, chip.Read32(0xffffff84));
            Assert.Equal(!write ? new byte[] { 0, 1, 2, 3 } : width == 1 ? new byte[] { 0xab, 1, 2, 3 }
                : new byte[] { 0xab, 0xcd, 0xef, 0x12 }, bus.Memory[0x300..0x304]);
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void PhysicalDmaFinalWriteSetsTransferEndForMasterStopButNotChannelAbort(bool channelOnly, bool block)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 1); uint control = block ? 0x5e01u : 0x5a01u;
            chip.Write32(0xffffff8c, control); chip.Write32(0xffffffb0, 1);
            bus.Transferred = () =>
            {
                if (bus.Beats[^1].Cycle.Type != Sh7095BusCycleType.DmaWrite) return;
                bus.Transferred = null;
                if (channelOnly) chip.Write32(0xffffff8c, control & ~1u); else chip.Write32(0xffffffb0, 0);
            };
            chip.AdvanceCycles(40);
            Assert.Equal(0u, chip.Read32(0xffffff88)); Assert.Equal(channelOnly ? 0u : 2u, chip.Read32(0xffffff8c) & 2);
            Assert.Single(bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite));
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalDmaNmiFinishesTheAcceptedUnitThenResumesFromUpdatedRegisters(bool block)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, block ? 5u : 2u); chip.Write32(0xffffff8c, block ? 0x5e01u : 0x5a01u); chip.Write32(0xffffffb0, 1);
            bus.Transferred = () => { bus.Transferred = null; chip.SetNmiInput(false); };
            chip.AdvanceCycles(40); int words = block ? 4 : 1;
            Assert.Equal(words, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DmaRead));
            Assert.Equal(words, bus.Beats.Count(b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite));
            Assert.Equal(1u, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffff8c) & 2);
            Assert.Equal(0x20000100u + (uint)words * 4, chip.Read32(0xffffff80));
            chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(10); Assert.Equal(1u, chip.Read32(0xffffff88));
            Assert.Equal(3u, chip.Read32(0xffffffb0)); chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(40);
            Assert.Equal(0u, chip.Read32(0xffffff88)); Assert.Equal(2u, chip.Read32(0xffffff8c) & 2);
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void PhysicalDmaStopBeforeBusGrantProducesNoBeatAndPreservesPreviousBusHistory(int stop)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x5a01);
            bus.Beats.Clear(); bus.HeldUntil = chip.Ticks + 100; chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(3);
            // Taking account of the real bus release precedes the cancellation being tested.
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            if (stop == 0) chip.Write32(0xffffffb0, 0);
            else if (stop == 1) chip.Write32(0xffffff8c, 0x5a00);
            else chip.SetNmiInput(false);
            chip.AdvanceCycles(0); Assert.Empty(bus.Beats);
            Assert.Equal(2u, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffff8c) & 2);
            byte[] after = new byte[Sh7095.ContextSize]; chip.SaveContext(after); Assert.True(Sh7095.CanLoadContext(after));
            const int history = global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.PhysicalBusOffset + 64;
            Assert.Equal(before[history..(history + 13)], after[history..(history + 13)]);
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PhysicalDmaAbortRestoresTheAlreadyIssuedSdramBurstTailWithoutMoreReadsOrWrites()
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0040); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x26000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 5); chip.Write32(0xffffff8c, 0x5e01); chip.Write32(0xffffffb0, 1); bus.Beats.Clear();
            bus.Transferred = () => { bus.Transferred = null; chip.Write32(0xffffffb0, 0); };
            chip.AdvanceCycles(4);
            Assert.Single(bus.Beats); Assert.Equal(Sh7095BusCycleType.DmaRead, bus.Beats[0].Cycle.Type);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            bus.Beats.Clear(); chip.AdvanceCycles(20); Assert.Empty(bus.Beats); Assert.Equal(5u, chip.Read32(0xffffff88));
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(state); chip.AdvanceCycles(20); Assert.Empty(bus.Beats);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.Clock = null; bus.Transferred = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalDmaStopDuringTurnaroundDoesNotStartThePendingWrite(bool channelOnly)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); bus.Beats.Clear();
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(2); Assert.Equal(Sh7095BusCycleType.DmaRead, Assert.Single(bus.Beats).Cycle.Type);
            if (channelOnly) chip.Write32(0xffffff8c, 0x5a00); else chip.Write32(0xffffffb0, 0);
            chip.AdvanceCycles(10); Assert.Single(bus.Beats); Assert.Equal(2u, chip.Read32(0xffffff88));
            Assert.Equal(0x20000100u, chip.Read32(0xffffff80)); Assert.Equal(0x20000300u, chip.Read32(0xffffff84));
        }
        finally { bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalDmaSciReplacementCallbackLeavesNoOldTransferWork(bool restore)
    {
        var bus = new PhysicalTestBus(4); var chip = new Sh7095(bus, false); bus.Clock = () => chip.Ticks;
        try
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bus.Memory, 0x180);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bus.Memory.AsSpan(4), 0x300);
            byte[] saved = new byte[Sh7095.ContextSize];
            if (restore) { chip.Reset(); chip.SaveContext(saved); }
            chip.Write32(0xffffffe8, 0xa55a0000); chip.Write8(0xfffffe02, 0xa0); chip.Write8(0xfffffe71, 2);
            chip.Write32(0xffffff80, 0x200001ab); chip.Write32(0xffffff84, 0xfffffe03);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0045); chip.Write32(0xffffffb0, 1);
            bool reset = false;
            chip.SerialTransmitChanged = high => { if (!high && !reset) { reset = true; if (restore) chip.LoadContext(saved); else chip.Reset(); } };
            bus.Beats.Clear(); chip.AdvanceCycles(3);
            Assert.True(reset); Assert.Equal(0x180u, chip.Cpu.ProgramCounter); Assert.Equal(0x300u, chip.Cpu.R[15]);
            Assert.Single(bus.Beats.Where(b => b.Cycle.Type == Sh7095BusCycleType.DmaRead));
            Assert.DoesNotContain(bus.Beats, b => b.Cycle.Type == Sh7095BusCycleType.DmaWrite);
            Assert.Equal(0u, chip.Read32(0xffffffb0)); Assert.Equal(0u, chip.Read32(0xffffff8c));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            if (restore) Assert.Equal(saved, state);
        }
        finally { chip.SerialTransmitChanged = null; bus.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(1, 1, true)]
    [InlineData(1, 2, false)]
    [InlineData(1, 2, true)]
    [InlineData(1, 4, false)]
    [InlineData(1, 4, true)]
    [InlineData(2, 1, false)]
    [InlineData(2, 1, true)]
    [InlineData(2, 2, false)]
    [InlineData(2, 2, true)]
    [InlineData(2, 4, false)]
    [InlineData(2, 4, true)]
    [InlineData(4, 1, false)]
    [InlineData(4, 1, true)]
    [InlineData(4, 2, false)]
    [InlineData(4, 2, true)]
    [InlineData(4, 4, false)]
    [InlineData(4, 4, true)]
    public void SingleAddressDmaCouplesDackAndMemoryWithoutAccessingTheIgnoredAddress(int width, int size, bool toMemory)
    {
        var host = new PhysicalTestBus(width);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); // Ordinary memory, zero software waits.
            int channel = size == 2 ? 1 : 0;
            uint b = 0xffffff80u + (uint)channel * 16;
            uint ignored = 0xfffffffdu; // Deliberately unaligned and not an external memory address.
            uint memory = 0x00000300;
            int sizeCode = size == 1 ? 0 : size == 2 ? 1 : 2;
            bool high = width == 2;
            uint expectedBusData = 0;
            for (int i = 0; i < size; i++) expectedBusData = (expectedBusData << 8) | (byte)((toMemory ? 0x80 : 0) + i);
            chip.Write32(0xffffff60, memory); chip.Write32(0xffffff70, expectedBusData);
            chip.Write16(0xffffff78, 0x1008);
            chip.Write16(0xffffff68, (ushort)((toMemory ? 0xa8 : 0xa4) | (sizeCode + 1)));
            uint control = 0x5009u | (uint)(sizeCode << 10) | (toMemory ? 0x100u : 0u) | (high ? 0x80u : 0u);
            host.DackInput = new Queue<byte>(Enumerable.Range(0, size * 3).Select(i => (byte)(0x80 + i)));
            chip.Write32(b, toMemory ? ignored : memory);
            chip.Write32(b + 4, toMemory ? memory : ignored);
            chip.Write32(b + 8, 3); chip.Write32(b + 12, control);
            host.Beats.Clear(); // Reset-vector reads belong to construction, before the measured DMA.
            chip.SetDreq(channel, true); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(100);
            Assert.Equal(0u, chip.Read32(b + 8)); Assert.Equal(2u, chip.Read32(b + 12) & 2);
            Assert.Equal(ignored, chip.Read32(b + (toMemory ? 0u : 4u)));
            Assert.Equal(memory + (uint)size * 3, chip.Read32(b + (toMemory ? 4u : 0u)));
            Assert.Equal(0u, chip.Read32(0xffffffb0) & 4); // Ignored address must not cause AE.
            Assert.Equal(3 * Math.Max(1, size / width), host.Beats.Count);
            foreach (var beat in host.Beats)
            {
                Assert.Equal(toMemory ? Sh7095BusCycleType.DmaSingleWrite : Sh7095BusCycleType.DmaSingleRead, beat.Cycle.Type);
                Assert.Equal(channel, beat.Cycle.DmaChannel); Assert.Equal(high, beat.Cycle.DackActiveHigh);
                Assert.InRange(beat.Cycle.Address, memory, memory + (uint)size * 3 - 1);
                Assert.Equal(2ul, beat.At - beat.Cycle.StartCycle);
            }
            Assert.Equal(0x40, chip.Read16(0xffffff78) & 0x40);
            if (toMemory)
            {
                Assert.Equal(Enumerable.Range(0, size * 3).Select(i => (byte)(0x80 + i)), host.Memory.Skip((int)memory).Take(size * 3));
                Assert.Empty(host.DackInput); Assert.Empty(host.DackOutput);
            }
            else Assert.Equal(Enumerable.Range(0, size * 3).Select(i => (byte)i), host.DackOutput);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 1)] [InlineData(false, 3)] [InlineData(true, 1)] [InlineData(true, 3)]
    public void SingleAddressDmaRestoresPartialPhysicalOperands(bool toMemory, int captureAt)
    {
        var host = new PhysicalTestBus(1);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); // Ordinary memory, zero software waits.
            host.DackInput = new Queue<byte>(Enumerable.Range(0, 8).Select(i => (byte)(0x80 + i)));
            chip.Write32(0xffffff80, toMemory ? 0xfffffffdu : 0x300u);
            chip.Write32(0xffffff84, toMemory ? 0x300u : 0xfffffffdu);
            chip.Write32(0xffffff88, 2);
            chip.Write32(0xffffff8c, toMemory ? 0x5909u : 0x5809u);
            chip.SetDreq(0, true); chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(captureAt);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            Assert.True(Sh7095.CanLoadContext(saved));
            byte[] memory = host.Memory.ToArray(), input = host.DackInput.ToArray(), output = host.DackOutput.ToArray();
            host.Beats.Clear(); chip.AdvanceCycles(50);
            var trace = host.Beats.ToArray(); byte[] finalMemory = host.Memory.ToArray(), finalOutput = host.DackOutput.ToArray();
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(saved); host.Memory = memory; host.DackInput = new Queue<byte>(input); host.DackOutput = output.ToList();
            host.Beats.Clear(); chip.AdvanceCycles(50);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual);
            Assert.Equal(trace, host.Beats); Assert.Equal(finalMemory, host.Memory);
            Assert.Equal(finalOutput, host.DackOutput); Assert.Equal(expected, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void DackOrdinaryBusHasOnePulsePerBeatAndEndsAtThePrecedingFallingEdge(bool write, bool high)
    {
        var host = new PhysicalTestBus(1);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signal =>
        {
            Assert.Equal(signal.Cycle, chip.Ticks);
            Assert.Equal(signal.High, chip.ReadDackPin(signal.Channel));
            signals.Add(signal);
        };
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0x400);
            chip.Write32(0xffffff88, 1);
            chip.Write32(0xffffff8c, 0x0a01u | (write ? 0x100u : 0u) | (high ? 0x80u : 0u));
            ulong started = chip.Ticks;
            chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(20);
            Assert.Equal(8, signals.Count);
            for (int i = 0; i < 4; i++)
            {
                var start = signals[2 * i]; var end = signals[2 * i + 1];
                Assert.Equal(0, start.Channel); Assert.Equal(0, end.Channel);
                Assert.Equal(high, start.High); Assert.Equal(!high, end.High);
                Assert.False(start.FallingEdge); Assert.True(end.FallingEdge);
                Assert.Equal(started + (write ? 9ul : 0ul) + (ulong)i * 2, start.Cycle);
                Assert.Equal(start.Cycle + 1, end.Cycle); // Two-clock beat ends one half-clock later.
            }
            Assert.Equal(!high, chip.ReadDackPin(0));
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DackRestorationKeepsThePendingHalfClockWithoutReplayingTheActiveEdge(bool single)
    {
        var host = new PhysicalTestBus(1);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signals.Add;
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0x400);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, single ? 0x0809u : 0x0a01u);
            if (single) chip.SetDreq(0, true);
            ulong started = chip.Ticks;
            chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(1);
            Assert.Single(signals); Assert.False(chip.ReadDackPin(0));
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            Assert.True(Sh7095.CanLoadContext(saved));
            foreach (int field in new[] { 49, 50, 60 })
            {
                byte[] invalid = saved.ToArray(); invalid[6436 + field] = field == 49 ? (byte)2 : (byte)1;
                Assert.False(Sh7095.CanLoadContext(invalid));
            }
            byte[] wrongDeadline = saved.ToArray();
            System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(wrongDeadline.AsSpan(6436 + 52), chip.Ticks + 2);
            Assert.False(Sh7095.CanLoadContext(wrongDeadline));

            byte[] memory = host.Memory.ToArray(); byte[] output = host.DackOutput.ToArray();
            signals.Clear(); chip.AdvanceCycles(30);
            var expected = signals.ToArray(); byte[] final = new byte[Sh7095.ContextSize]; chip.SaveContext(final);
            chip.LoadContext(saved); host.Memory = memory; host.DackOutput = output.ToList();
            signals.Clear(); Assert.False(chip.ReadDackPin(0)); chip.AdvanceCycles(30);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual);
            Assert.Equal(expected, signals); Assert.Equal(final, actual);
            Assert.True(signals[0].FallingEdge); Assert.Equal(started + 1, signals[0].Cycle);
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void DackSdramBurstIncludesRowOrPrechargeAndPulsesForEachSubsequentBeat(int warm)
    {
        var host = new PhysicalTestBus(4);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signals.Add;
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, warm == 0 ? 0xa55a0040u : 0xa55a0240u);
            chip.Write32(0xffffffe8, 0xa55a0000);
            if (warm != 0)
            {
                chip.Read32(warm == 1 ? 0x26000300u : 0x26001300u);
                chip.AdvanceCycles(3); // Complete the three invalid beats of that scalar SDRAM warm-up.
            }
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x400);
            chip.Write32(0xffffff88, 4); chip.Write32(0xffffff8c, 0x0e01);
            ulong started = chip.Ticks; chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(50);
            Assert.Equal(8, signals.Count);
            ulong firstEnd = started + (warm == 2 ? 3ul : 2ul);
            for (int i = 0; i < 4; i++)
            {
                Assert.False(signals[2 * i].High); Assert.True(signals[2 * i + 1].High);
                Assert.False(signals[2 * i].FallingEdge); Assert.True(signals[2 * i + 1].FallingEdge);
                Assert.Equal(i == 0 ? started : firstEnd + (ulong)i, signals[2 * i].Cycle);
                Assert.Equal(firstEnd + (ulong)i, signals[2 * i + 1].Cycle);
            }
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DackSdramScalarReadRemainsActiveAcrossDiscardedDataAndTheFollowingWriteAndRestore()
    {
        var host = new PhysicalTestBus(4);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signals.Add;
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0001); chip.Write32(0xffffffec, 0xa55a0040); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x400);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0a01);
            ulong started = chip.Ticks; chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(4);
            Assert.Equal(3, signals.Count); Assert.False(chip.ReadDackPin(0));
            Assert.Equal(started, signals[0].Cycle); Assert.False(signals[0].FallingEdge);
            Assert.Equal(started + 2, signals[1].Cycle); Assert.True(signals[1].FallingEdge);
            Assert.Equal(started + 3, signals[2].Cycle); Assert.False(signals[2].FallingEdge);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved); Assert.True(Sh7095.CanLoadContext(saved));
            byte[] memory = host.Memory.ToArray(); signals.Clear(); chip.AdvanceCycles(30);
            var expected = signals.ToArray(); Assert.Single(expected);
            Assert.True(expected[0].High); Assert.True(expected[0].FallingEdge); Assert.Equal(started + 8, expected[0].Cycle);
            byte[] final = new byte[Sh7095.ContextSize]; chip.SaveContext(final);
            chip.LoadContext(saved); host.Memory = memory; signals.Clear();
            Assert.False(chip.ReadDackPin(0)); chip.AdvanceCycles(30);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual);
            Assert.Equal(expected, signals); Assert.Equal(final, actual);
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DackCallbackResetCannotResumeTheOldTransferOrFetchVectorsInsideTheCallback(bool falling)
    {
        var host = new PhysicalTestBus(4);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        bool reset = false; int beatsDuringReset = 0;
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signal =>
        {
            if (reset || signal.FallingEdge != falling) return;
            reset = true; int before = host.Beats.Count;
            chip.Reset(); beatsDuringReset = host.Beats.Count - before;
        };
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0x400);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x0a01);
            host.Beats.Clear(); chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(20);
            Assert.True(reset); Assert.Equal(0, beatsDuringReset);
            Assert.DoesNotContain(host.Beats, b => b.Cycle.Type is Sh7095BusCycleType.DmaRead or Sh7095BusCycleType.DmaWrite);
            Assert.Equal(0u, chip.Read32(0xffffff88)); Assert.True(chip.ReadDackPin(0));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2)] [InlineData(3)] [InlineData(0x800)]
    public void DackCoversDramRowActivationAndBurstRomNibbleAddresses(uint mode)
    {
        bool rom = mode == 0x800;
        var host = new PhysicalTestBus(1);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signals.Add;
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0000u | mode); chip.Write32(0xffffffec, 0xa55a0000);
            chip.Write32(0xffffffe8, rom ? 0xa55a0001u : 0xa55a0000u);
            chip.Write32(0xffffff80, rom ? 0x300u : 0x06000300u);
            chip.Write32(0xffffff84, 0x02000400); chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0a01);
            ulong started = chip.Ticks; chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(40);
            ulong[] starts = rom ? [0, 3, 5, 7] : [0, 3];
            ulong[] ends = rom ? [2, 4, 6, 8] : [2, 5];
            Assert.Equal(2 * starts.Length, signals.Count);
            for (int i = 0; i < starts.Length; i++)
            {
                Assert.Equal(started + starts[i], signals[2 * i].Cycle); Assert.False(signals[2 * i].FallingEdge);
                Assert.False(signals[2 * i].High);
                Assert.Equal(started + ends[i], signals[2 * i + 1].Cycle); Assert.True(signals[2 * i + 1].FallingEdge);
                Assert.True(signals[2 * i + 1].High);
            }
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void DackWriteIncludesMemoryRowActivation(uint mode)
    {
        var host = new PhysicalTestBus(4);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signals.Add;
        chip.DackChanged += onDack;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0000u | mode); chip.Write32(0xffffffec, 0xa55a0040); chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0b01);
            ulong started = chip.Ticks; chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(30);
            Assert.Equal(2, signals.Count);
            Assert.Equal(started + 3, signals[0].Cycle); Assert.False(signals[0].FallingEdge); Assert.False(signals[0].High);
            Assert.Equal(started + (mode == 1 ? 4ul : 5ul), signals[1].Cycle); Assert.True(signals[1].FallingEdge); Assert.True(signals[1].High);
        }
        finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(3)]
    public void DackWaitsExtendThePulseAndHalfClockCallbacksCannotSaveAnIncompleteClock(int waits)
    {
        var host = new PhysicalTestBus(4) { Waits = waits };
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        var signals = new List<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal>();
        Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = signals.Add;
        chip.DackChanged += onDack; bool rejected = false;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0001);
            chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0x400);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0a01);
            ulong started = chip.Ticks;
            host.ClockAdvanced = () =>
            {
                if (signals.Count != 2 || chip.Ticks != started + 2 + (ulong)waits) return;
                byte[] untouched = Enumerable.Repeat((byte)0x55, Sh7095.ContextSize).ToArray();
                Assert.Throws<InvalidOperationException>(() => chip.SaveContext(untouched));
                Assert.All(untouched, value => Assert.Equal(0x55, value)); rejected = true;
            };
            chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(30);
            Assert.Equal(2, signals.Count); Assert.Equal(started, signals[0].Cycle);
            Assert.Equal(started + 2 + (ulong)waits, signals[1].Cycle); Assert.True(signals[1].FallingEdge);
            Assert.True(rejected);
        }
        finally { host.ClockAdvanced = null; chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void UnobservedDackKeepsWholeClockLevelsDataAndContextsIdentical()
    {
        List<byte[]>? reference = null; List<bool>? levels = null; byte[]? memory = null;
        foreach (bool observe in new[] { false, true })
        {
            var host = new PhysicalTestBus(4);
            var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
            Action<global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095DmaSignal> onDack = _ => { };
            if (observe) chip.DackChanged += onDack;
            try
            {
                chip.Write32(0xffffffe8, 0xa55a0000);
                chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0x400);
                chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x0a01); chip.Write32(0xffffffb0, 1);
                var states = new List<byte[]>(); var pins = new List<bool>();
                foreach (int clocks in new[] { 0, 1, 1, 1, 2, 20 })
                {
                    chip.AdvanceCycles(clocks); pins.Add(chip.ReadDackPin(0));
                    byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
                    Assert.True(Sh7095.CanLoadContext(state)); states.Add(state);
                }
                if (observe)
                {
                    Assert.Equal(levels, pins); Assert.Equal(memory, host.Memory);
                    Assert.Equal(reference!.Count, states.Count);
                    for (int i = 0; i < states.Count; i++) Assert.Equal(reference[i], states[i]);
                }
                else { reference = states; levels = pins; memory = host.Memory.ToArray(); }
            }
            finally { chip.DackChanged -= onDack; chip.Cpu.ClearCodeCache(); }
        }
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 4)]
    [InlineData(1, 8)]
    [InlineData(1, 12)]
    [InlineData(2, 0)]
    [InlineData(2, 4)]
    [InlineData(2, 8)]
    [InlineData(2, 12)]
    [InlineData(4, 0)]
    [InlineData(4, 4)]
    [InlineData(4, 8)]
    [InlineData(4, 12)]
    public void PhysicalCacheFillWrapsWithinTheLineAndReadsTheRequestedLongwordLast(int width, int offset)
    {
        var host = new PhysicalTestBus(width);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); chip.Write8(0xfffffe92, 1); host.Beats.Clear();
            ulong started = chip.Ticks;
            uint address = 0x300u + (uint)offset;
            Assert.Equal(System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(host.Memory.AsSpan((int)address, 4)), chip.Read32(address));
            Assert.Equal((ulong)(32 / width), chip.Ticks - started);
            uint[] expected = Enumerable.Range(0, 16 / width).Select(i => 0x300u + (uint)((offset + 4 + i * width) & 15)).ToArray();
            Assert.Equal(expected, host.Beats.Select(b => b.Cycle.Address));
            Assert.All(host.Beats, b => Assert.Equal(Sh7095BusCycleType.DataRead, b.Cycle.Type));
            int count = host.Beats.Count;
            for (int i = 0; i < 16; i += 4)
                Assert.Equal(System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(host.Memory.AsSpan(0x300 + i, 4)), chip.Read32(0x300u + (uint)i));
            Assert.Equal(count, host.Beats.Count); // Subsequent reads hit the completed line.
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(4)] [InlineData(12)]
    public void PhysicalCacheFillRestoresItsRotatedPendingOperandWithoutReplayingCompletedReads(int offset)
    {
        var host = new PhysicalTestBus(4);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        byte[]? saved = null;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000); chip.Write8(0xfffffe92, 1);
            ulong captureAt = chip.Ticks + 2;
            host.ClockAdvanced = () =>
            {
                if (saved is not null || chip.Ticks != captureAt) return;
                saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            };
            uint address = 0x300u + (uint)offset, value = chip.Read32(address);
            Assert.NotNull(saved); Assert.True(Sh7095.CanLoadContext(saved));
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            host.ClockAdvanced = null; chip.LoadContext(saved!); host.Beats.Clear();
            Assert.Equal(value, chip.Read32(address)); Assert.Equal(3, host.Beats.Count);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { host.ClockAdvanced = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void PhysicalCacheExecutionMatchesInterpreterAndNativeWithoutSpeculativeFillsAndWithCodeInvalidation(bool littleEndian)
    {
        ulong clocks = 0; uint pc = 0, sr = 0; uint[]? registers = null;
        foreach (bool native in new[] { false, true })
        {
            var host = new PhysicalTestBus(4) { TrackCode = true };
            var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
            try
            {
                ushort[] code = [0xe001, 0x7001, 0xaffc, 0x0009];
                for (int i = 0; i < code.Length; i++)
                {
                    if (littleEndian) System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(host.Memory.AsSpan(0x100 + i * 2, 2), code[i]);
                    else System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(host.Memory.AsSpan(0x100 + i * 2, 2), code[i]);
                }
                uint program = littleEndian ? 0x04000100u : 0x100u;
                if (littleEndian) chip.Write32(0xffffffe0, 0xa55a1000);
                chip.Write32(0xffffffe8, 0xa55a0000); chip.Write8(0xfffffe92, 1);
                chip.Cpu.UseFullX64Blocks = chip.Cpu.UseMultiInstructionX64Blocks = chip.Cpu.UseCompiledBlocks = native;
                chip.Cpu.AccelerateIdleLoops = false; chip.Cpu.ProgramCounter = program; host.Beats.Clear();
                chip.Execute(64);
                Assert.Equal(new[] { program + 4, program + 8, program + 12, program }, host.Beats.Select(b => b.Cycle.Address));
                Assert.All(host.Beats, b => Assert.Equal(Sh7095BusCycleType.InstructionFetch, b.Cycle.Type));
                if (native)
                {
                    Assert.True(chip.Cpu.FullNativeInstructions > 0);
                    Assert.Equal(clocks, chip.Ticks); Assert.Equal(pc, chip.Cpu.ProgramCounter);
                    Assert.Equal(sr, chip.Cpu.StatusRegister); Assert.Equal(registers, chip.Cpu.R);
                }
                else { clocks = chip.Ticks; pc = chip.Cpu.ProgramCounter; sr = chip.Cpu.StatusRegister; registers = chip.Cpu.R.ToArray(); }
                chip.Write16(program + 2, 0x7002); host.Beats.Clear();
                chip.Cpu.ProgramCounter = program + 2; chip.Cpu.R[0] = 0; chip.Execute(1);
                Assert.Equal(2u, chip.Cpu.R[0]); Assert.Empty(host.Beats);
            }
            finally { chip.Cpu.ClearCodeCache(); }
        }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)] [InlineData(true, true)]
    public void LogicalCacheFillChargesAllAccessesAndCoalescesOnlyWithoutAnObservableDeadline(bool ram, bool eventDuringFill)
    {
        var host = new CacheTimingBus { Ram = ram };
        var chip = new Sh7095(host); host.Clock = () => chip.Ticks;
        try
        {
            chip.Write8(0xfffffe92, 1); host.Advances = 0;
            ulong started = chip.Ticks;
            if (eventDuringFill) host.EventAt = started + 6;
            uint expected = 0x308u ^ (eventDuringFill ? 0x10000000u : 0u);
            Assert.Equal(expected, chip.Read32(0x308));
            Assert.Equal(12ul, chip.Ticks - started);
            Assert.Equal(new[] { 0x30cu, 0x300u, 0x304u, 0x308u }, host.Fetches.Select(f => f.Address));
            Assert.Equal(ram && !eventDuringFill ? 1 : 4, host.Advances);
            if (!ram || eventDuringFill)
                Assert.Equal(new[] { started + 3, started + 6, started + 9, started + 12 }, host.Fetches.Select(f => f.At));
            if (eventDuringFill)
            {
                Assert.Equal(0x30cu, chip.Read32(0x30c));
                Assert.Equal(0x10000300u, chip.Read32(0x300));
            }
            int reads = host.Fetches.Count; ulong beforeHit = chip.Ticks;
            Assert.Equal(expected, chip.Read32(0x308)); Assert.Equal(reads, host.Fetches.Count); Assert.Equal(beforeHit, chip.Ticks);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    private sealed class CacheTimingBus : ISh2Bus
    {
        public bool Ram, EventDelivered;
        public Func<ulong>? Clock;
        public ulong EventAt = ulong.MaxValue;
        public int Advances;
        public List<(uint Address, ulong At)> Fetches = [];
        public int WaitStates(uint address, bool write) => 2;
        public bool IsTimedAccess(uint address) => !Ram;
        public ulong NextEventCycle => EventDelivered ? ulong.MaxValue : EventAt;
        public void AdvanceCycles(int cycles)
        {
            if (cycles != 0) Advances++;
            if ((Clock?.Invoke() ?? 0) >= EventAt) EventDelivered = true;
        }
        public uint Fetch32(uint address) { Fetches.Add((address, Clock?.Invoke() ?? 0)); return address ^ (EventDelivered ? 0x10000000u : 0u); }
        public byte Read8(uint address) => 0;
        public ushort Read16(uint address) => 0;
        public uint Read32(uint address) => 0;
        public void Write8(uint address, byte value) { }
        public void Write16(uint address, ushort value) { }
        public void Write32(uint address, uint value) { }
    }

    [Theory]
    [InlineData(2)] [InlineData(4)]
    public void PhysicalLittleEndianCacheKeepsByteWordLongAndWriteThroughViewsConsistent(int width)
    {
        var host = new PhysicalTestBus(4);
        var chip = new Sh7095(host, false); host.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe0, 0xa55a1000); chip.Write32(0xffffffe4, width == 2 ? 0xa55a00ecu : 0xa55a00fcu);
            chip.Write32(0xffffffe8, 0xa55a0000); chip.Write8(0xfffffe92, 1);
            const uint address = 0x04000300, through = 0x24000300;
            Assert.Equal(0x03020100u, chip.Read32(address)); Assert.Equal(0x0100, chip.Read16(address)); Assert.Equal(0, chip.Read8(address));
            chip.Write8(address, 0x5a); Assert.Equal(0x0302015au, chip.Read32(address));
            Assert.Equal(chip.Read32(through), chip.Read32(address));
            chip.Write16(address + 2, 0x1234); Assert.Equal(0x1234015au, chip.Read32(address));
            Assert.Equal(0x1234, chip.Read16(address + 2)); Assert.Equal(0x12, chip.Read8(address + 3));
            Assert.Equal(chip.Read32(through), chip.Read32(address));
            chip.Write32(address, 0x55667788); Assert.Equal(0x55667788u, chip.Read32(address));
            Assert.Equal(0x7788, chip.Read16(address)); Assert.Equal(0x88, chip.Read8(address));
            Assert.Equal(chip.Read32(through), chip.Read32(address));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    private sealed class PhysicalTestBus(int width) : ISh2Bus,
        global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Interfaces.ISh7095ExternalBus
    {
        public bool RamHint;
        public bool IsTimedAccess(uint address) => !RamHint;
        public byte[] Memory = Enumerable.Range(0, 4096).Select(i => (byte)i).ToArray();
        public Func<ulong>? Clock;
        public Action? Transferred, ClockAdvanced;
        public ulong HeldUntil;
        public int Waits, WaitQueries;
        public bool TrackCode;
        public long CodeVersion(uint address) => TrackCode ? 0 : -1;
        public Queue<byte> DackInput = new();
        public List<byte> DackOutput = [];
        public List<(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095BusCycle Cycle, ulong At)> Beats = [];
        public int Area0Width => width;
        public bool BusAvailable => (Clock?.Invoke() ?? 0) >= HeldUntil;
        public ulong NextSignalEvent => HeldUntil;
        public int AdditionalWaitStates(in global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095BusCycle cycle)
        { WaitQueries++; return Waits; }
        public global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095BusResponse Transfer(
            in global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models.Sh7095BusCycle cycle)
        {
            Beats.Add((cycle, Clock?.Invoke() ?? cycle.StartCycle));
            if (cycle.Type is >= Sh7095BusCycleType.Refresh and <= Sh7095BusCycleType.SelfRefreshExit)
            { Transferred?.Invoke(); return new(0); }
            uint address = cycle.Address & ~(uint)(cycle.Width - 1), value = 0;
            bool write = cycle.Type is Sh7095BusCycleType.DataWrite or Sh7095BusCycleType.DmaWrite or Sh7095BusCycleType.DmaSingleWrite;
            for (int i = 0; i < cycle.Width; i++)
            {
                int p = (int)(address + (uint)i) & 4095;
                if (write && (cycle.ByteEnable & (1 << i)) != 0)
                    Memory[p] = cycle.Type == Sh7095BusCycleType.DmaSingleWrite ? DackInput.Dequeue()
                        : (byte)(cycle.Data >> ((cycle.Width - i - 1) * 8));
                if (cycle.Type == Sh7095BusCycleType.DmaSingleRead && (cycle.ByteEnable & (1 << i)) != 0)
                    DackOutput.Add(Memory[p]);
                value = (value << 8) | Memory[p];
            }
            Transferred?.Invoke(); return new(value);
        }
        public void AdvanceCycles(int cycles) => ClockAdvanced?.Invoke();
        public byte Read8(uint a) => throw new InvalidOperationException("Unexpected logical data read.");
        public ushort Read16(uint a) => throw new InvalidOperationException("Unexpected logical data read.");
        public uint Read32(uint a) => throw new InvalidOperationException("Unexpected logical data read.");
        public void Write8(uint a, byte value) => throw new InvalidOperationException("Unexpected logical data write.");
        public void Write16(uint a, ushort value) => throw new InvalidOperationException("Unexpected logical data write.");
        public void Write32(uint a, uint value) => throw new InvalidOperationException("Unexpected logical data write.");
    }

}
