using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.YGR.YGR019A;

public sealed class Ygr019aRegisterTests
{
    // Oracles: Ymir CDBWriteWord normal accesses, not debugger poke operations.
    [Theory]
    [InlineData(0x02u, 0x000F)]
    [InlineData(0x04u, 0x0003)]
    [InlineData(0x08u, 0x0003)]
    [InlineData(0x0Au, 0x0070)]
    [InlineData(0x0Cu, 0x0003)]
    [InlineData(0x0Eu, 0xFFFF)]
    [InlineData(0x18u, 0x003F)]
    [InlineData(0x1Au, 0x00D7)]
    [InlineData(0x1Cu, 0x00FF)]
    [InlineData(0x1Eu, 0x3FFF)]
    public void LocalWriteMasksMatchTheNormalAccessReference(uint offset, int expected)
    {
        var chip = new Ygr019a(() => { }, () => { }, static _ => { });
        chip.LocalWriteWord(offset, 0xFFFF);
        Assert.Equal(expected, chip.LocalReadWord(offset));
        Assert.Equal(expected, chip.LocalReadWord(offset));
    }

    [Fact]
    public void CommandAndResponseEventsAreIndependentAndBothAreLatched()
    {
        int commandInterrupts = 0, cdInterrupts = 0;
        var chip = new Ygr019a(() => commandInterrupts++, () => cdInterrupts++, static _ => { });
        chip.HostWriteWord(0x24, 0x1234);
        Assert.Equal(1, chip.LocalReadWord(4));
        Assert.Equal(0x1234, chip.LocalReadWord(0x16));
        chip.LocalWriteWord(0x16, 0xABCD);
        Assert.Equal(0xABCD, chip.HostReadWord(0x26));
        Assert.Equal(3, chip.LocalReadWord(4));
        Assert.Equal(0xABCDABCDu, chip.HostReadLong(0x24));
        Assert.Equal(3, chip.LocalReadWord(4));
        Assert.Equal(1, commandInterrupts);
        Assert.Equal(0, cdInterrupts);
    }

    [Fact]
    public void CdEventsUseTheirOwnMaskAndAndAcknowledgementPreservesOtherBits()
    {
        int callbacks = 0;
        var chip = new Ygr019a(() => { }, () => callbacks++, static _ => { });
        chip.HostWriteWord(0x0C, 0xFFFF);
        chip.CdIrq(0x10);
        Assert.Equal(0, callbacks);
        Assert.Equal(0x10, chip.LocalReadWord(6));
        chip.LocalWriteWord(0x0A, 0x20);
        chip.HostWriteWord(0x0C, 0);
        chip.CdIrq(0x60);
        Assert.Equal(1, callbacks);
        Assert.Equal(0x70, chip.LocalReadWord(6));
        chip.LocalWriteWord(6, 0xFFDF);
        Assert.Equal(0x50, chip.LocalReadWord(6));
        Assert.Equal(0x20, chip.LocalReadWord(0x0A));
        Assert.Equal(0, chip.HostReadWord(0x0C));
        chip.CdIrq(0x80);
        Assert.Equal(0x50, chip.LocalReadWord(6));
        Assert.Equal(1, callbacks);
        chip.LocalWriteWord(6, 0);
        chip.CdIrq(0x20);
        Assert.Equal(2, callbacks);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0x10, 1)]
    [InlineData(0x20, 0)]
    public void SectorCompletionRaisesOnlyTheSectorEvent(int mask, int expectedCallbacks)
    {
        int callbacks = 0;
        var chip = new Ygr019a(() => { }, () => callbacks++, static _ => { });
        chip.LocalWriteWord(0x0A, (ushort)mask);
        chip.CompleteCdSector();
        Assert.Equal(0x10, chip.LocalReadWord(6));
        Assert.Equal(expectedCallbacks, callbacks);
    }

    [Fact]
    public void SectorNotificationDoesNotAllocate()
    {
        int callbacks = 0;
        var chip = new Ygr019a(() => { }, () => callbacks++, static _ => { });
        chip.LocalWriteWord(0x0A, 0x10);
        for (int i = 0; i < 1000; i++) chip.CompleteCdSector();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) chip.CompleteCdSector();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
        Assert.Equal(11000, callbacks);
    }
}
