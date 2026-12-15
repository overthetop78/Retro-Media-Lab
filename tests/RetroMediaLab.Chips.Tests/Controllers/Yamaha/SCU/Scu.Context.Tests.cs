using System.IO;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
public sealed class ScuContextTests
{
    private static byte[] Capture(Scu scu)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        scu.CaptureContext(writer);
        return stream.ToArray();
    }

    private static void Restore(Scu scu, byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var reader = new BinaryReader(stream);
        scu.RestoreContext(reader);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Fact]
    public void PendingDmaTimerAndInterruptsResumeIdenticallyOnAnotherInstance()
    {
        var firstBus = new ScuTestBus();
        var secondBus = new ScuTestBus();
        using var first = new Scu(firstBus, true);
        using var second = new Scu(secondBus, true);
        first.Reset();
        second.Reset();
        for (uint i = 0; i < 128; i += 4)
            firstBus.WriteLong(0x00201000 + i, 0xa0000000 + i);
        first.WriteLong(0, 0x00201000);
        first.WriteLong(4, 0x06002000);
        first.WriteLong(8, 128);
        first.WriteLong(12, 0x102);
        first.WriteLong(20, 7);
        first.WriteLong(16, 1);
        first.WriteLong(0x94, 5);
        first.WriteLong(0x98, 1);
        first.SendHBlankIn();
        first.Execute(5);
        byte[] context = Capture(first);
        firstBus.Memory.CopyTo(secondBus.Memory, 0);
        Restore(second, context);
        Assert.Equal(context, Capture(second));
        first.Execute(512);
        second.Execute(512);
        Assert.Equal(firstBus.Memory, secondBus.Memory);
        Assert.Equal(Capture(first), Capture(second));
        first.WriteLong(0xa0, 0);
        second.WriteLong(0xa0, 0);
        Assert.Equal(firstBus.Interrupts, secondBus.Interrupts);
    }

    [Fact]
    public void StateAndResetAreIsolatedAndRejectOtherContextFormats()
    {
        using var first = new Scu(new ScuTestBus(), false);
        using var second = new Scu(new ScuTestBus(), false);
        first.Reset();
        second.Reset();
        byte[] original = Capture(second);
        first.WriteLong(0, 0x12345678);
        first.WriteLong(0x94, 17);
        Assert.Equal(original, Capture(second));
        Assert.Throws<ChipException>(() => Restore(second, new byte[8]));
        using var timed = new Scu(new ScuTestBus(), true);
        Assert.Throws<ChipException>(() => Restore(timed, Capture(first)));
    }

    [Fact]
    public void MaskedInterruptsAreDeliveredByPriorityAndStatusClearAcknowledgesThem()
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, false);
        scu.Reset();
        scu.SendDrawEnd();
        scu.SendVBlankIn();
        scu.SendVBlankIn();
        Assert.Empty(bus.Interrupts);
        scu.WriteLong(0xa0, 0xbffe);
        Assert.Equal((0x40, 15), Assert.Single(bus.Interrupts));
        scu.WriteLong(0xa4, 0);
        scu.WriteLong(0xa0, 0);
        Assert.Single(bus.Interrupts);
    }
}
