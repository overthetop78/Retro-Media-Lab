using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH2;

public sealed class Sh2BusWaitTests
{
    [Theory]
    [InlineData(0x05800000u)]
    [InlineData(0x03400000u)]
    public void ExternalWaitRangeIsConfiguredByTheMachine(uint region)
    {
        Sh2Core core = new(false, false);
        Sh2Bus bus = new(core, (_, _) => { });
        int calls = 0;
        bus.Initialize(new Sh2ExternalBusConnections(
            address => bus.ReadCacheRefill(address),
            (address, data, read, size) => bus.DmaAccess(address, data, read, size),
            0x0FF00000, region), (_, size) => { calls++; return size == 2; }, 0x0FF00000, region);
        Assert.True(bus.CheckWait(region, 2));
        Assert.True(bus.CheckWait(region | 0xA000FFFF, 2));
        Assert.Equal(2, calls);
        Assert.False(bus.CheckWait(region - 1, 2));
        Assert.False(bus.CheckWait(region + 0x100000, 2));
        Assert.Equal(2, calls);
        Assert.False(bus.CheckWait(region, 1));
        Assert.Equal(3, calls);
    }
}
