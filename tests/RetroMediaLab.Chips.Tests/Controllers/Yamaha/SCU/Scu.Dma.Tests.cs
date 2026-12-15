using RetroMediaLab.Chips.Controllers.Yamaha.SCU;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
public sealed class ScuDmaTests
{
    private static Scu Create(ScuTestBus bus, bool timed)
    {
        using var scu = new Scu(bus, timed);
        scu.Reset();
        scu.WriteLong(0xa0, 0);
        return scu;
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(1, false, false)]
    [InlineData(2, false, false)]
    [InlineData(0, true, false)]
    [InlineData(1, true, false)]
    [InlineData(2, true, false)]
    [InlineData(0, false, true)]
    [InlineData(1, false, true)]
    [InlineData(2, false, true)]
    [InlineData(0, true, true)]
    [InlineData(1, true, true)]
    [InlineData(2, true, true)]
    public void EveryChannelCopiesDirectAndIndirectData(int channel, bool timed, bool indirect)
    {
        var bus = new ScuTestBus();
        var scu = Create(bus, timed);
        uint offset = (uint)channel * 0x20;
        for (uint i = 0; i < 16; i += 4)
            bus.WriteLong(0x00201000 + i, 0x12340000 + i);
        bus.WriteLong(0x00203000, 16);
        bus.WriteLong(0x00203004, 0x06002000);
        bus.WriteLong(0x00203008, 0x80201000);
        scu.WriteLong(offset, 0x00201000);
        scu.WriteLong(offset + 4, indirect ? 0x00203000u : 0x06002000u);
        scu.WriteLong(offset + 8, 16);
        scu.WriteLong(offset + 12, 0x102);
        scu.WriteLong(offset + 20, indirect ? 0x01000007u : 7u);
        bus.Writes = 0;
        scu.WriteLong(offset + 16, 1);
        if (timed)
            Assert.Equal(0, bus.Writes);
        scu.Execute(512);
        for (uint i = 0; i < 16; i += 4)
            Assert.Equal(0x12340000 + i, bus.ReadLong(0x06002000 + i));
        Assert.Contains((channel == 0 ? 0x4b : channel == 1 ? 0x4a : 0x49, channel == 0 ? 5 : 6), bus.Interrupts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EventDma2UsesItsOwnIncrementAndSelectedTiming(bool timed)
    {
        var bus = new ScuTestBus();
        var scu = Create(bus, timed);
        for (uint i = 0; i < 16; i += 4)
            bus.WriteLong(0x00201000 + i, 0x55550000 + i);
        scu.WriteLong(0x0c, 0x100);
        scu.WriteLong(0x40, 0x00201000);
        scu.WriteLong(0x44, 0x06002000);
        scu.WriteLong(0x48, 16);
        scu.WriteLong(0x4c, 0x102);
        scu.WriteLong(0x54, 2);
        scu.WriteLong(0x50, 0x100);
        bus.Writes = 0;
        scu.SendHBlankIn();
        Assert.Equal(timed ? 0 : 4, bus.Writes);
        scu.Execute(512);
        for (uint i = 0; i < 16; i += 4)
            Assert.Equal(0x55550000 + i, bus.ReadLong(0x06002000 + i));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void EveryEventRespectsTimedDmaEvenWhenItsInterruptIsMasked(int factor)
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, true);
        scu.Reset();
        bus.WriteLong(0x00201000, 0xaabbccdd);
        scu.WriteLong(0, 0x00201000);
        scu.WriteLong(4, 0x06002000);
        scu.WriteLong(8, 4);
        scu.WriteLong(12, 0x102);
        scu.WriteLong(20, (uint)factor);
        scu.WriteLong(16, 0x100);
        bus.Writes = 0;
        Action[] signals = [scu.SendVBlankIn, scu.SendVBlankOut, scu.SendHBlankIn, scu.SendTimer0, scu.SendTimer1, scu.SendSoundRequest, scu.SendDrawEnd];
        signals[factor]();
        Assert.Equal(0, bus.Writes);
        scu.Execute(64);
        Assert.Equal(0xaabbccddu, bus.ReadLong(0x06002000));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForcedStopAndResetCancelInFlightDmaWithoutCompletionInterrupt(bool reset)
    {
        var bus = new ScuTestBus();
        var scu = Create(bus, true);
        scu.WriteLong(0, 0x00201000);
        scu.WriteLong(4, 0x06002000);
        scu.WriteLong(8, 4096);
        scu.WriteLong(12, 0x102);
        scu.WriteLong(20, 7);
        scu.WriteLong(16, 1);
        scu.Execute(2);
        int writes = bus.Writes;
        if (reset)
            scu.Reset();
        else
            scu.WriteLong(0x60, 1);
        scu.Execute(2048);
        Assert.Equal(writes, bus.Writes);
        Assert.Equal(0u, scu.ReadLong(0x7c) & 0x1110);
        Assert.DoesNotContain(bus.Interrupts, item => item.Vector is >= 0x49 and <= 0x4b);
    }

    [Fact]
    public void BusWaitSuspendsAndThenResumesTheQueuedTransfer()
    {
        var bus = new ScuTestBus
        {
            Wait = true
        };
        var scu = Create(bus, true);
        bus.WriteLong(0x00201000, 0x12345678);
        scu.WriteLong(0, 0x00201000);
        scu.WriteLong(4, 0x06002000);
        scu.WriteLong(8, 4);
        scu.WriteLong(12, 0x102);
        scu.WriteLong(20, 7);
        scu.WriteLong(16, 1);
        bus.Writes = 0;
        scu.Execute(64);
        Assert.Equal(0, bus.Writes);
        bus.Wait = false;
        scu.Execute(64);
        Assert.Equal(0x12345678u, bus.ReadLong(0x06002000));
    }
}
