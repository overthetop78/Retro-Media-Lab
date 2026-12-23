using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH4;

public sealed class Sh4CyclesRatioTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void SelectedRatioScalesInstructionAndExternalAccessCosts(int ratio)
    {
        // Construction alone allocates no native CPU memory or execution worker.
        var machine = new Sh4Machine();
        machine.SetCpuCycleRatio(ratio);
        var cycles = new Sh4Cycles();
        cycles.Initialize(machine.Runtime.Context);
        var instruction = new Sh4OpcodeDescriptor(null, null, 0, 0,
            (Sh4OpcodeFlags)0, null, 3, 3, Sh4ExecutionUnit.CO, 0, 0);

        Assert.Equal(3 * ratio, cycles.CountCycles(instruction));
        Assert.Equal(10 * ratio, cycles.ReadAccessCycles(0x005F6800, 4));
        Assert.Equal(10 * ratio, cycles.WriteAccessCycles(0x005F6800, 4));
    }

    [Fact]
    public void RatioDefaultsToEightAndBelongsToEachMachine()
    {
        var first = new Sh4Machine();
        var second = new Sh4Machine();

        Assert.Equal(8, first.CpuCycleRatio);
        first.SetCpuCycleRatio(2);
        Assert.Equal(2, first.CpuCycleRatio);
        Assert.Equal(8, second.CpuCycleRatio);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidRatioDoesNotChangeTheConfiguredValue(int ratio)
    {
        var machine = new Sh4Machine();

        Assert.Throws<ArgumentOutOfRangeException>(() => machine.SetCpuCycleRatio(ratio));
        Assert.Equal(8, machine.CpuCycleRatio);
    }
}
