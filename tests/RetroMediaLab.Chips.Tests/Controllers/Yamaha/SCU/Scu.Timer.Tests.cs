using RetroMediaLab.Chips.Controllers.Yamaha.SCU;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
public sealed class ScuTimerTests
{
    [Theory]
    [InlineData(0, 2048)]
    [InlineData(1, 4)]
    [InlineData(3, 12)]
    [InlineData(511, 2044)]
    public void Timer1CountsAtQuarterClockAndZeroMeans512(int reload, int clocks)
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, true);
        scu.Reset();
        scu.WriteLong(0xa0, 0);
        scu.WriteLong(0x94, (uint)reload);
        scu.WriteLong(0x98, 1);
        scu.SendHBlankIn();
        scu.Execute((uint)clocks - 1);
        Assert.DoesNotContain(bus.Interrupts, item => item.Vector == 0x44);
        scu.Execute(1);
        Assert.Single(bus.Interrupts, item => item.Vector == 0x44);
        scu.Execute(4096);
        Assert.Single(bus.Interrupts, item => item.Vector == 0x44);
    }

    [Fact]
    public void Timer1DoesNotReloadAnActiveCountAndHonorsSelectedLine()
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, false);
        scu.Reset();
        scu.WriteLong(0xa0, 0);
        scu.WriteLong(0x90, 2);
        scu.WriteLong(0x94, 5);
        scu.WriteLong(0x98, 0x101);
        scu.SendVBlankOut();
        scu.SendHBlankIn();
        scu.Execute(8);
        scu.SendHBlankIn();
        scu.Execute(11);
        Assert.DoesNotContain(bus.Interrupts, item => item.Vector == 0x44);
        scu.Execute(1);
        Assert.Single(bus.Interrupts, item => item.Vector == 0x43);
        Assert.Single(bus.Interrupts, item => item.Vector == 0x44);
        scu.SendHBlankIn();
        scu.Execute(20);
        Assert.Single(bus.Interrupts, item => item.Vector == 0x44);
    }

    [Fact]
    public void DisabledTimersDoNotGenerateInterrupts()
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, true);
        scu.Reset();
        scu.WriteLong(0xa0, 0);
        scu.WriteLong(0x94, 1);
        scu.SendHBlankIn();
        scu.Execute(4096);
        Assert.DoesNotContain(bus.Interrupts, item => item.Vector is 0x43 or 0x44);
        scu.WriteLong(0x98, 1);
        scu.SendHBlankIn();
        scu.WriteLong(0x98, 0);
        scu.Execute(4096);
        Assert.DoesNotContain(bus.Interrupts, item => item.Vector == 0x44);
    }
}
