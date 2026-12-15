using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.YGR.YGR019A;

public sealed class Ygr019aHostInterruptTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MaskAcknowledgementAndResetDriveBothLevels(bool longMaskWrite)
    {
        var levels = new List<bool>();
        var chip = new Ygr019a(() => { }, () => { }, levels.Add);
        chip.LocalWriteWord(0x1E, 3);
        Assert.False(Assert.Single(levels));
        if (longMaskWrite) chip.HostWriteLong(0x0C, 0xFFFF0003);
        else chip.HostWriteWord(0x0E, 3);
        Assert.True(levels[^1]);
        chip.HostWriteWord(0x0A, 0xFFFE);
        Assert.True(levels[^1]);
        Assert.Equal(2, chip.LocalReadWord(0x1E));
        chip.HostWriteWord(8, 0xFFFD);
        Assert.False(levels[^1]);
        chip.LocalWriteWord(0x1E, 2);
        Assert.True(levels[^1]);
        chip.Reset();
        Assert.False(levels[^1]);
        Assert.Equal(0, chip.HostReadWord(8));
        Assert.Equal(0, chip.HostReadWord(0x0C));
    }

    [Fact]
    public void CdMasksCannotDriveOrClearTheHostLine()
    {
        var levels = new List<bool>();
        var chip = new Ygr019a(() => { }, () => { }, levels.Add);
        chip.HostWriteWord(0x0C, 1);
        chip.LocalWriteWord(0x1E, 1);
        int count = levels.Count;
        chip.LocalWriteWord(0x0A, 0x70);
        chip.CdIrq(0x70);
        chip.LocalWriteWord(6, 0);
        Assert.Equal(count, levels.Count);
        Assert.True(levels[^1]);
    }

    [Fact]
    public void HostLineUpdatesDoNotAllocate()
    {
        bool level = false;
        var chip = new Ygr019a(() => { }, () => { }, value => level = value);
        chip.LocalWriteWord(0x1E, 1);
        for (int i = 0; i < 1000; i++) chip.HostWriteWord(0x0C, 1);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) chip.HostWriteWord(0x0C, 1);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
        Assert.True(level);
    }
}
