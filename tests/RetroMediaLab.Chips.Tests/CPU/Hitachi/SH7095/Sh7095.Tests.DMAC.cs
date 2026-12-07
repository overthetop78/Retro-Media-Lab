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
}
