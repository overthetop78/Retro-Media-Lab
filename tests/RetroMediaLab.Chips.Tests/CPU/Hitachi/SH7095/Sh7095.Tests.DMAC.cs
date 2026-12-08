using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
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
    public void DmaStopsBeforeTheNextTransactionWhenDmaorIsDisabledDuringARead()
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
            Assert.Equal(1, bus.Writes);
            Assert.Equal(7u, chip.Read32(0xffffff88));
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
            chip.AdvanceCycles(4);
            int reads = ((count + 3) / 4) * 4;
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
            Assert.Equal(0x06000300u, next);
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
            Assert.Equal(6219, data.Length);
            Assert.Equal(0x70950005u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data));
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
    [InlineData(0x70950005u, 2)] [InlineData(0x70950005u, 255)]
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
            chip.AdvanceCycles(2);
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
