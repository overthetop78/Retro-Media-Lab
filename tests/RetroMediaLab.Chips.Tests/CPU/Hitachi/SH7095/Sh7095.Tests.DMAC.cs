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
}
