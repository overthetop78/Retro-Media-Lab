using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH4;

public sealed class Sh4CyclesRatioTests
{
    [Fact]
    public void DispatchIndexKeepsEveryPcBitAndIssueHistory()
    {
        foreach (uint pc in new[] { 0u, 2u, 0x0C000002u, 0x8C000002u, 0xAC000002u, 0xFFFFFFFEu })
        {
            for (uint issue = 0; issue < 32; issue++)
            {
                ulong index = Sh4CompilationConstants.DispatchAddress(pc, issue);
                Assert.Equal(pc, Sh4CompilationConstants.GuestPc(index));
                Assert.Equal(issue, Sh4CompilationConstants.IssueAt(index));
                Assert.Equal(0ul, index >> Sh4CompilationConstants.DispatchBits);
                Assert.Equal(0ul, index & 1);
                Assert.Equal(0u, Sh4CompilationConstants.BudgetAt(index));
                foreach (uint remaining in new uint[] { 1, 8, 32, Sh4Scheduler.TimeSlice, 0x7fff })
                {
                    ulong prefix = index | ((ulong)remaining << Sh4CompilationConstants.BudgetShift);
                    Assert.Equal(pc, Sh4CompilationConstants.GuestPc(prefix));
                    Assert.Equal(issue, Sh4CompilationConstants.IssueAt(prefix));
                    Assert.Equal(remaining, Sh4CompilationConstants.BudgetAt(prefix));
                    Assert.Equal(index, prefix & Sh4CompilationConstants.FullBlockMask);
                }
            }
        }
    }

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

        uint history = 0;
        Assert.Equal(3 * ratio, cycles.CountCycles(instruction, ref history));
        Assert.Equal(10 * ratio, cycles.ReadAccessCycles(0x005F6800, 4));
        Assert.Equal(10 * ratio, cycles.WriteAccessCycles(0x005F6800, 4));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(32)]
    public void IssueAndMemoryHistorySurviveEveryBlockBoundary(int ratio)
    {
        var machine = new Sh4Machine();
        machine.SetCpuCycleRatio(ratio);
        var context = machine.Runtime.Context;
        var memory = new Sh4OpcodeDescriptor(null, null, 0, 0, Sh4OpcodeFlags.Normal, null,
            1, 1, Sh4ExecutionUnit.LS, 2, 0);
        var arithmetic = new Sh4OpcodeDescriptor(null, null, 0, 0, Sh4OpcodeFlags.Normal, null,
            1, 1, Sh4ExecutionUnit.EX, 0, 0);
        Sh4OpcodeDescriptor[] program = [memory, memory, memory, memory, arithmetic, arithmetic, memory];
        // The first four LS issue alone. EX pairs with LS on either side of the second EX.
#if SH4_STRICT_MODE
        int[] clocks = [1, 1, 1, 1, 0, 1, 0];
#else
        int[] clocks = [3, 3, 3, 1, 0, 1, 0];
#endif
        for (int split = 1; split < program.Length; split++)
        {
            uint state = 0;
            for (int part = 0; part < 2; part++)
            {
                var decoder = new Sh4Cycles();
                decoder.Initialize(context);
                var block = new Sh4RuntimeBlockInfo { IssueState = state };
                for (int i = part == 0 ? 0 : split; i < (part == 0 ? split : program.Length); i++)
                    Assert.Equal(clocks[i] * ratio, decoder.CountCycles(program[i], ref block.IssueState));
                state = block.IssueState;
            }
        }
    }

    [Theory]
    [InlineData(264, 13)]
    [InlineData(1, 21)]
    [InlineData(-2, 0)]
    public unsafe void PeripheralClockExcludesTheUnexecutedSuffix(int remaining, int reserved)
    {
        var machine = new Sh4Machine();
        Sh4ContextData raw = default;
        var cpu = machine.Runtime.Context;
        cpu.BindNativeAddress((nuint)(&raw));
        try
        {
            var cycles = new Sh4Cycles();
            cycles.Initialize(cpu);
            cpu.CycleCounter = remaining;
            ulong expected = cycles.Now();
            cpu.CycleCounter -= reserved;
            *(uint*)(cpu.NativeAddress + Sh4CompilationConstants.PrepaidCyclesOffset) = (uint)reserved;
            Assert.Equal(expected, cycles.Now());
        }
        finally
        {
            cpu.BindNativeAddress(0);
        }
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
