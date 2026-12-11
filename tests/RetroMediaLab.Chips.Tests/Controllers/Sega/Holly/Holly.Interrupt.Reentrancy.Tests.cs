using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed class HollyInterruptReentrancyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CallbackCannotPublishStaleHigherPriorityLevels(bool reset)
    {
        using var machine = new HollyTestContext();
        machine.Chip.Initialize();
        machine.Chip.Reset(true);
        const uint mask = 1u << (int)HollyInterruptId.YuvDma;
        machine.Chip.Write(HollyChip.SB_IML2NRM_addr, mask);
        machine.Chip.Write(HollyChip.SB_IML4NRM_addr, mask);
        machine.Chip.Write(HollyChip.SB_IML6NRM_addr, mask);
        machine.Host.PendingChanged = (level, pending) =>
        {
            if (level != HollyInterruptLevel.Level2 || !pending)
                return;
            machine.Host.PendingChanged = null;
            if (reset)
                machine.Chip.Reset(false);
            else
                machine.Chip.Write(HollyChip.SB_ISTNRM_addr, mask);
        };

        machine.Chip.Interrupts.RaiseInterrupt(HollyInterruptId.YuvDma);

        Assert.False(machine.Host.Interrupts[HollyInterruptLevel.Level4]);
        Assert.False(machine.Host.Interrupts[HollyInterruptLevel.Level6]);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & mask);
    }
}
