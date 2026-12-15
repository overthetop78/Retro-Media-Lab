using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.YGR.YGR019A;

public sealed class Ygr019aFifoLocalTests
{
    [Fact]
    public void LastLocalReadInHostDirectionActivatesTransferEnable()
    {
        var chip = new Ygr019a(() => { }, () => { }, _ => { });
        chip.LocalWriteWord(2, 1);
        chip.HostWriteWord(0, 0x1234);
        chip.HostWriteWord(0, 0xABCD);
        Assert.Equal(0x1234, chip.LocalReadWord(0));
        Assert.Equal(1, chip.LocalReadWord(2));
        Assert.Equal(0xABCD, chip.LocalReadWord(0));
        Assert.Equal(5, chip.LocalReadWord(2));
        Assert.False(chip.DreqAsserted());
    }

    [Fact]
    public void HostReadDoesNotApplyTheLocalTransferEnableTransition()
    {
        var chip = new Ygr019a(() => { }, () => { }, _ => { });
        chip.LocalWriteWord(2, 1);
        chip.HostWriteWord(0, 0x1234);
        Assert.Equal(0x1234, chip.HostReadWord(0));
        Assert.Equal(1, chip.LocalReadWord(2));
    }

    [Fact]
    public void LocalWriteClearsTransferEnableOnlyInHostDirection()
    {
        var chip = new Ygr019a(() => { }, () => { }, _ => { });
        chip.LocalWriteWord(2, 5);
        chip.LocalWriteWord(0, 0xABCD);
        Assert.Equal(1, chip.LocalReadWord(2));
        Assert.False(chip.DreqAsserted());
        Assert.Equal(0xABCD, chip.LocalReadWord(0));
        Assert.Equal(5, chip.LocalReadWord(2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void LocalToHostOperationsPreserveTheConfiguredTransferEnable(int control)
    {
        var chip = new Ygr019a(() => { }, () => { }, _ => { });
        chip.LocalWriteWord(2, (ushort)control);
        chip.LocalWriteWord(0, 0x5AA5);
        Assert.Equal(control, chip.LocalReadWord(2));
        Assert.Equal(0x5AA5, chip.LocalReadWord(0));
        Assert.Equal(control, chip.LocalReadWord(2));
    }

    [Fact]
    public void SynchronizeHostInterruptRepublishesTheCurrentComputedLevel()
    {
        var levels = new List<bool>();
        var chip = new Ygr019a(() => { }, () => { }, levels.Add);
        chip.SynchronizeHostInterrupt();
        Assert.False(levels[^1]);
        chip.LocalWriteWord(0x1E, 1);
        chip.HostWriteWord(0x0C, 1);
        chip.SynchronizeHostInterrupt();
        Assert.True(levels[^1]);
        chip.HostWriteWord(8, 0);
        chip.SynchronizeHostInterrupt();
        Assert.False(levels[^1]);
    }
}
