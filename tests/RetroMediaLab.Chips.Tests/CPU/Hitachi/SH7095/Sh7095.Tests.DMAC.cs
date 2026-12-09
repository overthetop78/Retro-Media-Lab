using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
    [Theory]
    [InlineData(0)] [InlineData(1)]
    public void DmaLongwordRegisterWritesMaskReservedBitsAndCannotSetTransferEnd(int channel)
    {
        var chip = new Sh7095(new DmaBus());
        try
        {
            uint start = 0xffffff80u + (uint)channel * 16;
            chip.Write32(start + 8, 0xff123456); Assert.Equal(0x123456u, chip.Read32(start + 8));
            chip.Write32(start + 12, 0xffff0002); Assert.Equal(0u, chip.Read32(start + 12));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)]
    public void DmaTransferEndRequiresReadThenWriteAndRestoresThatAcknowledge(int channel)
    {
        var chip = new Sh7095(new DmaBus());
        try
        {
            uint start = 0xffffff80u + (uint)channel * 16;
            chip.Write32(start, 0x06000300); chip.Write32(start + 4, 0x06000400);
            chip.Write32(start + 8, 1); chip.Write32(start + 12, 0x0201); chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(2);
            chip.Write32(start + 12, 0); // No status read: TE remains set.
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(2, state[140 + 0x18f + channel * 16] & 2);
            Assert.Equal(2u, chip.Read32(start + 12) & 2); chip.SaveContext(state);
            chip.Write32(start + 12, 0); Assert.Equal(0u, chip.Read32(start + 12) & 2);
            chip.LoadContext(state); chip.Write32(start + 12, 0); Assert.Equal(0u, chip.Read32(start + 12) & 2);
            chip.LoadContext(state); chip.Reset(); chip.SaveContext(state);
            Assert.Equal(0, state[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.DmaTransactionOffset + 5]);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2, 2)] [InlineData(3, 5)]
    public void LogicalDmaHasDistinctReadAndWriteEventsRatherThanAnAtomicUnit(int sizeCode, int count)
    {
        var bus = new DmaBus(); var chip = new Sh7095(bus);
        try
        {
            var events = new List<(char Access, ulong At)>(); ulong start = chip.Ticks;
            bus.AfterDmaRead = () => events.Add(('R', chip.Ticks - start));
            bus.AfterDmaWrite = () => events.Add(('W', chip.Ticks - start));
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, (uint)count); chip.Write32(0xffffff8c, (uint)(0x5201 | sizeCode << 10)); chip.Write32(0xffffffb0, 1);
            var expected = new List<(char Access, ulong At)>(); ulong at = 0;
            for (int remaining = count; remaining > 0;)
            {
                int reads = sizeCode == 3 ? 4 : 1, writes = Math.Min(reads, remaining);
                for (int i = 0; i < reads; i++) expected.Add(('R', ++at));
                for (int i = 0; i < writes; i++) expected.Add(('W', ++at));
                remaining -= writes;
            }
            chip.AdvanceCycles((int)at); Assert.Equal(expected, events); Assert.Equal(0u, chip.Read32(0xffffff88));
        }
        finally { bus.AfterDmaRead = bus.AfterDmaWrite = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2, 2, 1)] [InlineData(2, 2, 3)]
    [InlineData(3, 5, 2)] [InlineData(3, 5, 6)] [InlineData(3, 5, 10)]
    public void LogicalDmaRestoresPartiallyReadAndWrittenUnitsWithoutRepeatingAccesses(int sizeCode, int count, int captureAt)
    {
        var bus = new DmaBus(); var chip = new Sh7095(bus);
        try
        {
            var events = new List<(char Access, ulong At)>();
            bus.AfterDmaRead = () => events.Add(('R', chip.Ticks)); bus.AfterDmaWrite = () => events.Add(('W', chip.Ticks));
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, (uint)count); chip.Write32(0xffffff8c, (uint)(0x5201 | sizeCode << 10)); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(captureAt); byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            events.Clear(); bus.ReadAddresses.Clear(); bus.WriteAddresses.Clear(); chip.AdvanceCycles(30);
            var expectedEvents = events.ToArray(); var reads = bus.ReadAddresses.ToArray(); var writes = bus.WriteAddresses.ToArray();
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(state); events.Clear(); bus.ReadAddresses.Clear(); bus.WriteAddresses.Clear(); chip.AdvanceCycles(30);
            Assert.Equal(expectedEvents, events.ToArray()); Assert.Equal(reads, bus.ReadAddresses); Assert.Equal(writes, bus.WriteAddresses);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.AfterDmaRead = bus.AfterDmaWrite = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void LogicalDmaWaitStatesAndPendingDeadlineSurviveRestore()
    {
        var bus = new DmaBus { ReadWait = 2, WriteWait = 3 }; var chip = new Sh7095(bus);
        try
        {
            var events = new List<(char Access, ulong At)>();
            bus.AfterDmaRead = () => events.Add(('R', chip.Ticks)); bus.AfterDmaWrite = () => events.Add(('W', chip.Ticks));
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(5); Assert.Equal(new[] { ('R', 3UL) }, events.ToArray());
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            chip.AdvanceCycles(9); Assert.Equal(new[] { ('R', 3UL), ('W', 7UL), ('R', 10UL), ('W', 14UL) }, events.ToArray());
            byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            chip.LoadContext(state); events.Clear(); chip.AdvanceCycles(9);
            Assert.Equal(new[] { ('W', 7UL), ('R', 10UL), ('W', 14UL) }, events.ToArray());
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { bus.AfterDmaRead = bus.AfterDmaWrite = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, false)] [InlineData(true, true)]
    public void DmaZeroCountStartsAtSixteenMillionWordsRatherThanEnding(bool physical, bool block)
    {
        var pins = physical ? new PhysicalTestBus(4) : null;
        global::RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.ISh2Bus bus = pins is null ? new DmaBus() : pins;
        var chip = new Sh7095(bus, physical ? false : null); if (pins is not null) pins.Clock = () => chip.Ticks;
        try
        {
            chip.Write32(0xffffffe8, 0xa55a0000);
            chip.Write32(0xffffff80, 0x20000100); chip.Write32(0xffffff84, 0x20000300);
            chip.Write32(0xffffff88, 0); chip.Write32(0xffffff8c, block ? 0x5e01u : 0x5a01u); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(0); byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
            const int count = global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.DmaTransactionOffset + 16;
            Assert.Equal(0x1000000u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(state.AsSpan(count)));
            chip.AdvanceCycles(physical ? block ? 11 : 5 : block ? 5 : 2);
            Assert.Equal(0xffffffu, chip.Read32(0xffffff88)); Assert.Equal(0u, chip.Read32(0xffffff8c) & 2);
        }
        finally { if (pins is not null) pins.Clock = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void LogicalDmaRejectsSnapshotInsideAnUnfinishedDeviceCallbackWithoutWritingIt()
    {
        var bus = new DmaBus(); var chip = new Sh7095(bus);
        try
        {
            byte[] state = new byte[Sh7095.ContextSize]; Array.Fill(state, (byte)0xcc); bool observed = false;
            bus.AfterDmaRead = () => { Assert.Throws<InvalidOperationException>(() => chip.SaveContext(state)); observed = true; };
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x5a01); chip.Write32(0xffffffb0, 1); chip.AdvanceCycles(2);
            Assert.True(observed); Assert.All(state, value => Assert.Equal(0xcc, value));
            Assert.Equal(1, bus.DmaReads); Assert.Equal(1, bus.Writes); Assert.Equal(0u, chip.Read32(0xffffff88));
        }
        finally { bus.AfterDmaRead = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void DmaReadsDoNotUseCpuPollingAccesses(int sizeCode)
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            bus.CpuReads = 0;
            chip.Write32(0xffffff80, 0x06000300);
            chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 8);
            chip.Write32(0xffffff8c, (uint)(0x5201 | sizeCode << 10));
            chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(16);
            Assert.Equal(0u, chip.Read32(0xffffff88));
            Assert.Equal(0, bus.CpuReads);
            Assert.Equal(8, bus.DmaReads);
            Assert.Equal(8, bus.Writes);
            Assert.Equal(sizeCode == 0 ? 1 : sizeCode == 1 ? 2 : 4, bus.Width);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DmaStopsAtTheReadBusCycleWhenDmaorIsDisabled()
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            bus.AfterDmaRead = () => chip.Write32(0xffffffb0, 0);
            chip.Write32(0xffffff80, 0x06000300);
            chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 8);
            chip.Write32(0xffffff8c, 0x5201);
            chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(16);
            Assert.Equal(1, bus.DmaReads);
            Assert.Equal(0, bus.Writes); // Manual 9.3.8: DME aborts at the end of the read cycle.
            Assert.Equal(8u, chip.Read32(0xffffff88));
            Assert.Equal(0u, chip.Read32(0xffffffb0));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void SixteenByteDmaReadsCompleteBlocksAndWritesOnlyTheRemainingWords(int count)
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            chip.Write32(0xffffff80, 0x06000300);
            chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, (uint)count);
            chip.Write32(0xffffff8c, 0x4e01); // Fixed SM is ignored for 16-byte source; destination increments.
            chip.Write32(0xffffffb0, 1);
            int reads = ((count + 3) / 4) * 4;
            chip.AdvanceCycles(reads + count); // One logical bus cycle per read/write, no additional waits.
            Assert.Equal(Enumerable.Range(0, reads).Select(i => 0x06000300u + (uint)i * 4), bus.ReadAddresses);
            Assert.Equal(Enumerable.Range(0, count).Select(i => 0x06000400u + (uint)i * 4), bus.WriteAddresses);
            Assert.Equal(0x06000300u + (uint)reads * 4, chip.Read32(0xffffff80));
            Assert.Equal(0x06000400u + (uint)count * 4, chip.Read32(0xffffff84));
            Assert.Equal(0u, chip.Read32(0xffffff88));
            Assert.Equal(2u, chip.Read32(0xffffff8c) & 2);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DmaChannelPriorityAndRoundRobinPhaseSurviveContext(bool roundRobin)
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            for (int channel = 0; channel < 2; channel++)
            {
                uint b = 0xffffff80u + (uint)channel * 16;
                chip.Write32(b, 0x06000300u + (uint)channel * 16);
                chip.Write32(b + 4, 0x06000400);
                chip.Write32(b + 8, 2);
                chip.Write32(b + 12, 0x0a01);
            }
            chip.Write32(0xffffffb0, roundRobin ? 9u : 1u);
            chip.AdvanceCycles(2);
            Assert.Equal(roundRobin ? 0x06000310u : 0x06000300u, bus.ReadAddresses.Single());
            byte[] saved = new byte[Sh7095.ContextSize];
            chip.SaveContext(saved);
            chip.AdvanceCycles(2);
            uint next = bus.ReadAddresses.Last();
            chip.LoadContext(saved);
            bus.ReadAddresses.Clear();
            chip.AdvanceCycles(2);
            Assert.Equal(next, bus.ReadAddresses.Single());
            Assert.Equal(roundRobin ? 0x06000300u : 0x06000310u, next);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void DmaPriorityRespectsCycleStealAndBurstAcrossRestoration(bool burst0, bool burst1, bool roundRobin)
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            for (int channel = 0; channel < 2; channel++)
            {
                uint b = 0xffffff80u + (uint)channel * 16;
                chip.Write32(b, 0x06000300u + (uint)channel * 16);
                chip.Write32(b + 4, 0x06000400);
                chip.Write32(b + 8, 3);
                bool burst = channel == 0 ? burst0 : burst1;
                chip.Write32(b + 12, 0x0a01u | (burst ? 0x10u : 0u));
            }
            chip.Write32(0xffffffb0, roundRobin ? 9u : 1u);
            chip.AdvanceCycles(2);
            byte[] saved = new byte[Sh7095.ContextSize];
            chip.SaveContext(saved);
            Assert.True(Sh7095.CanLoadContext(saved));
            chip.AdvanceCycles(10);
            int[] expected = roundRobin ? [1, 0, 1, 0, 1, 0]
                : burst0 ? [0, 0, 0, 1, 1, 1] : [0, 1, 0, 1, 0, 1];
            Assert.Equal(expected.Select(c => 0x06000300u + (uint)c * 16), bus.ReadAddresses);
            uint[] continuation = bus.ReadAddresses.Skip(1).ToArray();
            chip.LoadContext(saved);
            bus.ReadAddresses.Clear();
            chip.AdvanceCycles(10);
            Assert.Equal(continuation, bus.ReadAddresses);
            saved[6436 + 48] = 2;
            Assert.False(Sh7095.CanLoadContext(saved));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void GroupedDmaStopsAtTheTimerDeadlineAndKeepsTheEngagedWriteAndCallbackOrder()
    {
        var host = new DmaBus(); var chip = new Sh7095(host);
        var order = new List<string>();
        Action<bool> onTimer = high =>
        {
            if (!high) return;
            order.Add($"timer:{chip.Ticks}"); chip.Write32(0xffffffb0, 0);
        };
        chip.TimerOutputAChanged += onTimer;
        try
        {
            chip.Write8(0xfffffe17, 2); chip.Write16(0xfffffe14, 1);
            host.AfterDmaWrite = () => order.Add($"write:{chip.Ticks}");
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 16); chip.Write32(0xffffff8c, 0x0a01); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(32);
            Assert.Equal(new[] { "write:2", "write:4", "write:6", "timer:8", "write:8" }, order);
            // The register-write synchronization has already engaged the next read, as before batching.
            Assert.Equal(5, host.DmaReads);
            Assert.Equal(4, host.Writes); Assert.Equal(12u, chip.Read32(0xffffff88));
            Assert.Equal(4, chip.Read16(0xfffffe12));
        }
        finally { host.AfterDmaWrite = null; chip.TimerOutputAChanged -= onTimer; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void LogicalDreqEdgeTransfersOneCycleStealUnitOrTheCompleteBurst(bool burst)
    {
        var host = new DmaBus(); var chip = new Sh7095(host); host.CpuReads = 0;
        try
        {
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 3); chip.Write32(0xffffff8c, burst ? 0x0851u : 0x0841u);
            chip.Write32(0xffffffb0, 1); chip.SetDreq(0, true); chip.AdvanceCycles(20);
            Assert.Equal(burst ? 3 : 1, host.Writes); Assert.Equal(burst ? 0u : 2u, chip.Read32(0xffffff88));
            chip.AdvanceCycles(20); Assert.Equal(burst ? 3 : 1, host.Writes);
            if (!burst)
            {
                chip.SetDreq(0, false); chip.SetDreq(0, true); chip.AdvanceCycles(4);
                Assert.Equal(2, host.Writes); Assert.Equal(1u, chip.Read32(0xffffff88));
                chip.SetDreq(0, false); chip.SetDreq(0, true); chip.AdvanceCycles(4);
                Assert.Equal(3, host.Writes); Assert.Equal(0u, chip.Read32(0xffffff88));
            }
            Assert.Equal(2u, chip.Read32(0xffffff8c) & 2); Assert.Equal(0, host.CpuReads);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void PendingLogicalDreqEdgeSurvivesContextWhileTheOtherChannelOwnsTheUnit()
    {
        var host = new DmaBus(); var chip = new Sh7095(host); host.CpuReads = 0;
        try
        {
            for (int channel = 0; channel < 2; channel++)
            {
                uint b = 0xffffff80u + (uint)channel * 16;
                chip.Write32(b, 0x06000300u + (uint)channel * 16); chip.Write32(b + 4, 0x06000400);
                chip.Write32(b + 8, 1); chip.Write32(b + 12, 0x0841);
            }
            host.AfterDmaRead = () => chip.SetDreq(1, true);
            chip.Write32(0xffffffb0, 1); chip.SetDreq(0, true); chip.AdvanceCycles(1);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved); Assert.True(Sh7095.CanLoadContext(saved));
            Assert.Equal(2, saved[6436 + 61]);
            chip.AdvanceCycles(8); byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            Assert.Equal(2, host.Writes); Assert.Equal(new[] { 0x06000300u, 0x06000310u }, host.ReadAddresses);
            chip.LoadContext(saved); host.ReadAddresses.Clear(); chip.AdvanceCycles(8);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual);
            Assert.Equal(new[] { 0x06000310u }, host.ReadAddresses); Assert.Equal(expected, actual);
        }
        finally { host.AfterDmaRead = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void DmaReadsAndWritesTheInternalFrtRegisterWithoutUsingTheExternalCpuBus(bool write)
    {
        var host = new DmaBus(); var chip = new Sh7095(host); host.CpuReads = 0;
        try
        {
            chip.Write8(0xfffffe16, 3); // External FRT clock keeps the sampled counter stable.
            if (!write) chip.Write16(0xfffffe12, 0x1234);
            chip.Write32(0xffffff80, write ? 0x06000300u : 0xfffffe12u);
            chip.Write32(0xffffff84, write ? 0xfffffe12u : 0x06000400u);
            chip.Write32(0xffffff88, 1); chip.Write32(0xffffff8c, 0x0601); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(1);
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved); Assert.True(Sh7095.CanLoadContext(saved));
            chip.AdvanceCycles(1); byte[] expected = new byte[Sh7095.ContextSize]; chip.SaveContext(expected);
            Assert.Equal(0x1234, chip.Read16(0xfffffe12)); Assert.Equal(0u, chip.Read32(0xffffff88));
            Assert.Equal(write ? 1 : 0, host.DmaReads); Assert.Equal(write ? 0 : 1, host.Writes); Assert.Equal(0, host.CpuReads);
            chip.LoadContext(saved); chip.AdvanceCycles(1);
            byte[] actual = new byte[Sh7095.ContextSize]; chip.SaveContext(actual); Assert.Equal(expected, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)]
    public void ContextV2RestoresEachRawRoundRobinPhase(byte phase)
    {
        var chip = new Sh7095(new DmaBus());
        try
        {
            byte[] data = new byte[Sh7095.ContextSize];
            chip.SaveContext(data);
            Assert.Equal(6524, data.Length);
            Assert.Equal(0x70950010u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data));
            data[6144] = phase;
            Assert.True(Sh7095.CanLoadContext(data));
            chip.LoadContext(data);
            byte[] actual = new byte[data.Length];
            chip.SaveContext(actual);
            Assert.Equal(data, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x70950001u, 0)] [InlineData(0x70950001u, 1)]
    [InlineData(0x70950002u, 0)] [InlineData(0x70950002u, 1)]
    [InlineData(0x70950003u, 0)] [InlineData(0x70950003u, 1)]
    [InlineData(0x70950004u, 0)] [InlineData(0x70950004u, 1)]
    [InlineData(0x70950005u, 0)] [InlineData(0x70950005u, 1)]
    [InlineData(0x70950006u, 0)] [InlineData(0x70950006u, 1)]
    [InlineData(0x70950007u, 0)] [InlineData(0x70950007u, 1)]
    [InlineData(0x70950008u, 0)] [InlineData(0x70950008u, 1)]
    [InlineData(0x7095000fu, 0)] [InlineData(0x7095000fu, 1)]
    [InlineData(0x70950010u, 2)] [InlineData(0x70950010u, 255)]
    public void OldContextsAndInvalidRoundRobinPhasesAreRejectedWithoutMutation(uint signature, byte phase)
    {
        var chip = new Sh7095(new DmaBus());
        try
        {
            byte[] before = new byte[Sh7095.ContextSize];
            chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone();
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(invalid, signature);
            invalid[6144] = phase;
            Assert.False(Sh7095.CanLoadContext(invalid));
            Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] actual = new byte[before.Length];
            chip.SaveContext(actual);
            Assert.Equal(before, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6, 6, 0, 0x31)] [InlineData(2, 6, 0, 0x32)]
    [InlineData(4, 6, 0, 0x32)] [InlineData(2, 4, 0, 0)]
    [InlineData(6, 6, 3, 0x55)] [InlineData(6, 6, 4, 0x55)]
    public void DmaInterruptSelectionKeepsFlagsChannelOrderAndExternalPriority(byte first, byte second, int externalPriority, int expected)
    {
        var chip = new Sh7095(new DmaBus());
        try
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            io[0x18f] = first; io[0x19f] = second; io[0xe2] = 3;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(io.AsSpan(0x1a0, 4), 0xaabbccb1);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(io.AsSpan(0x1a8, 4), 0x112233b2);
            chip.SetExternalInterrupt(externalPriority, externalPriority == 0 ? 0 : 0x55);
            typeof(Sh7095).GetMethod("UpdateInterrupt", flags)!.CreateDelegate<Action>(chip)();
            Assert.Equal(expected, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0, 1, true, false, 1u, 1)] [InlineData(1, 1, true, false, 1u, 1)]
    [InlineData(0, 1, false, false, 1u, 0)] [InlineData(1, 1, false, false, 1u, 0)]
    [InlineData(0, 1, false, true, 1u, 1)] [InlineData(1, 1, false, true, 1u, 1)]
    [InlineData(0, 0, true, false, 1u, 0)] [InlineData(1, 3, true, false, 1u, 0)]
    [InlineData(0, 1, true, false, 0u, 0)] [InlineData(1, 1, true, false, 3u, 0)]
    [InlineData(0, 1, true, false, 5u, 0)] [InlineData(1, 1, true, false, 9u, 1)]
    public void DmaReadyTransfersOnlyWhenChannelAndRequestAreEnabled(int channel, byte flags, bool automatic, bool request, uint dmaor, int expected)
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            uint start = 0xffffff80u + (uint)channel * 16;
            chip.Write32(start, 0x06000300);
            chip.Write32(start + 4, 0x06000400);
            chip.Write32(start + 8, 1);
            chip.Write32(start + 12, (uint)(flags | 0x5000 | (automatic ? 0x200 : 0)));
            chip.SetDreq(channel, request);
            // Hardware status flags cannot be manufactured by software writes.
            var io = (byte[])typeof(Sh7095).GetField("_io", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(chip)!;
            io[0x1b3] = (byte)(dmaor & 6);
            io[0x18f + channel * 16] |= (byte)(flags & 2); // TE is a hardware outcome, like AE/NMIF above.
            chip.Write32(0xffffffb0, dmaor);
            chip.AdvanceCycles(2);
            Assert.Equal(expected, bus.DmaReads);
            Assert.Equal(expected, bus.Writes);
            Assert.Equal(expected == 1 ? 0u : 1u, chip.Read32(start + 8));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }
    [Theory]
    [InlineData(0x00000065u)] [InlineData(0x1234ffe5u)] [InlineData(0xffffff65u)]
    public void DivuVectorIgnoresUpperBytesAndMasksBitSeven(uint vector)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffee2, 0xf0); chip.Write32(0xffffff0c, vector); chip.Write32(0xffffff08, 3);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.Equal(0x65, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }
    public static IEnumerable<object[]> DmaReentrantAccesses()
    {
        foreach (bool restore in new[] { false, true })
            foreach (int size in new[] { 1, 2, 3 })
                foreach (bool write in new[] { false, true })
                    for (int access = 1; access <= (size == 3 ? 4 : 1); access++)
                        yield return new object[] { restore, size, write, access };
    }

    [Theory]
    [MemberData(nameof(DmaReentrantAccesses))]
    public void DmaDoesNotContinueAfterReentrantResetOrRestore(bool restore, int size, bool write, int access)
    {
        var bus = new DmaBus();
        var chip = new Sh7095(bus);
        try
        {
            byte[] replacement = new byte[Sh7095.ContextSize];
            chip.SaveContext(replacement);
            chip.Write32(0xffffff80, 0x06000300);
            chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 4);
            chip.Write32(0xffffff8c, (uint)(0x5201 | size << 10));
            chip.Write32(0xffffffb0, 1);
            Action interrupt = () =>
            {
                if ((write ? bus.Writes : bus.DmaReads) != access) return;
                if (restore) chip.LoadContext(replacement);
                else chip.Reset();
            };
            if (write) bus.AfterDmaWrite = interrupt;
            else bus.AfterDmaRead = interrupt;
            chip.AdvanceCycles(size == 3 ? 8 : 2); // Reach every distinct access of the unit before testing its interruption.
            Assert.Equal(write && size == 3 ? 4 : access, bus.DmaReads);
            Assert.Equal(write ? access : 0, bus.Writes);
            byte[] actual = new byte[Sh7095.ContextSize];
            chip.SaveContext(actual);
            Assert.Equal(replacement, actual);
        }
        finally { bus.AfterDmaRead = bus.AfterDmaWrite = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void NmiStopsDmaAfterItsCurrentUnitAndRequiresReadBeforeFlagClear()
    {
        var bus = new DmaBus(); var chip = new Sh7095(bus);
        try
        {
            chip.Write32(0xffffff80, 0x06000300); chip.Write32(0xffffff84, 0x06000400);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x5a01);
            chip.Write32(0xffffffb0, 1);
            bus.AfterDmaRead = () => { bus.AfterDmaRead = null; chip.SetNmiInput(false); };
            chip.AdvanceCycles(2);
            Assert.Equal(1, bus.DmaReads); Assert.Equal(1, bus.Writes);
            Assert.Equal(1u, chip.Read32(0xffffff88));
            chip.Write32(0xffffffb0, 1); // No status read yet.
            Assert.Equal(3u, chip.Read32(0xffffffb0));
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            chip.Reset(); chip.LoadContext(saved);
            chip.Write32(0xffffffb0, 1); // Restore also preserves the read acknowledgement.
            chip.AdvanceCycles(2);
            Assert.Equal(2, bus.DmaReads); Assert.Equal(2, bus.Writes);
            Assert.Equal(0u, chip.Read32(0xffffff88));
        }
        finally { bus.AfterDmaRead = null; chip.Cpu.ClearCodeCache(); }
    }

}
