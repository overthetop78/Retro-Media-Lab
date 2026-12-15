using System.Reflection;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.YGR.YGR019A;

public sealed class Ygr019aResetTests
{
    [Fact]
    public void GlobalResetClearsRegistersAndFifoWithoutSignallingInterrupts()
    {
        int callbacks = 0;
        var chip = new Ygr019a(() => callbacks++, () => callbacks++, static _ => { });
        foreach (uint offset in new uint[] { 4, 8, 0x0A, 0x0C, 0x0E, 0x10, 0x12,
            0x14, 0x16, 0x18, 0x1A, 0x1C, 0x1E })
            chip.LocalWriteWord(offset, 0xFFFF);
        chip.CdIrq(0x70);
        chip.HostWriteWord(0x0C, 0xFFFF);
        chip.HostWriteWord(0x18, 0x1234);
        chip.HostWriteWord(0x1C, 0x5678);
        chip.HostWriteWord(0x20, 0x9ABC);
        chip.HostWriteWord(0x24, 0xDEF0);
        chip.HostWriteWord(0x28, 0xFFFF);
        chip.LocalWriteWord(2, 1);
        chip.HostWriteWord(0, 0xA55A);
        int previousCallbacks = callbacks;
        chip.Reset();
        Assert.Equal(previousCallbacks, callbacks);
        for (uint offset = 2; offset <= 0x1E; offset += 2)
            Assert.Equal(0, chip.LocalReadWord(offset));
        foreach (uint offset in new uint[] { 8, 0x0C, 0x18, 0x1C, 0x20, 0x24, 0x28 })
            Assert.Equal(0, chip.HostReadWord(offset));
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (string field in new[] { "_fifoCount", "_fifoReadPointer", "_fifoWritePointer" })
            Assert.Equal(0, typeof(Ygr019a).GetField(field, flags)!.GetValue(chip));
        Assert.All((ushort[])typeof(Ygr019a).GetField("_fifo", flags)!.GetValue(chip)!,
            value => Assert.Equal(0, value));
        Assert.False(chip.DreqAsserted());
        Assert.False(chip.CheckFifoWait(0, 1));
    }

    [Fact]
    public void TransferControlResetKeepsBackingDataWhileGlobalResetErasesIt()
    {
        var chip = new Ygr019a(() => { }, () => { }, static _ => { });
        chip.LocalWriteWord(0, 0xABCD);
        chip.LocalWriteWord(2, 2);
        Assert.Equal(0xABCD, chip.LocalReadWord(0));
        chip.Reset();
        Assert.Equal(0, chip.LocalReadWord(0));
    }
}
