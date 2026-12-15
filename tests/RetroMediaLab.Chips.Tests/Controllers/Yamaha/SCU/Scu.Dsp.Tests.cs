using RetroMediaLab.Chips.Controllers.Yamaha.SCU;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
public sealed class ScuDspTests
{
    [Theory]
    [InlineData(0, 0x123400000001L, 0L, 0x123400000001L, 0u)]
    [InlineData(1, 0x1234ffff0000L, 0x0f0f00ffL, 0x12340f0f0000L, 0u)]
    [InlineData(2, 0x123480000000L, 1L, 0x123480000001L, 0x400000u)]
    [InlineData(3, 0x1234ffffffffL, 0xffffffffL, 0x123400000000L, 0x200000u)]
    [InlineData(4, 0x12347fffffffL, 1L, 0x123480000000L, 0x480000u)]
    [InlineData(4, 0x1234ffffffffL, 1L, 0x123400000000L, 0x300000u)]
    [InlineData(5, 0x123400000000L, 1L, 0x1234ffffffffL, 0x500000u)]
    [InlineData(5, 0x123480000000L, 1L, 0x12347fffffffL, 0x080000u)]
    [InlineData(6, 0x7fffffffffffL, 1L, 0x800000000000L, 0x480000u)]
    [InlineData(6, 0xffffffffffffL, 1L, 0L, 0x300000u)]
    [InlineData(6, 0x800000000000L, 0x800000000000L, 0L, 0x380000u)]
    [InlineData(8, 0x123400000001L, 0L, 0x123400000000L, 0x300000u)]
    [InlineData(9, 0x123400000001L, 0L, 0x123480000000L, 0x500000u)]
    [InlineData(10, 0x123480000000L, 0L, 0x123400000000L, 0x300000u)]
    [InlineData(11, 0x123480000000L, 0L, 0x123400000001L, 0x100000u)]
    [InlineData(15, 0x123401000000L, 0L, 0x123400000001L, 0x100000u)]
    public void AluUsesTheDocumentedWidthCarryAndSignedOverflow(int operation, long accumulator, long operand, long expected, uint flags)
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        ScuDspTestState.SetValue(scu, "AC", accumulator);
        ScuDspTestState.SetValue(scu, "P", operand);
        ScuDspTestState.Program(scu, ((uint)operation << 26) | (2u << 17));
        scu.Execute(2);
        Assert.Equal(expected, ScuDspTestState.Value(scu, "ALU"));
        Assert.Equal(expected, ScuDspTestState.Value(scu, "AC"));
        Assert.Equal(flags, scu.ReadLong(0x80) & 0x780000);
    }

    [Theory]
    [InlineData(0xf0000000u, false)]
    [InlineData(0xf8000000u, true)]
    public void EndAndEndiStopAndRaiseOnlyTheRequestedInterrupt(uint instruction, bool interrupt)
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, false);
        scu.Reset();
        scu.WriteLong(0xa0, 0);
        ScuDspTestState.Program(scu, instruction);
        scu.Execute(32);
        Assert.Equal(0u, scu.ReadLong(0x80) & 0x10000);
        Assert.Equal(interrupt, bus.Interrupts.Any(item => item.Vector == 0x45));
        Assert.Equal(1u, scu.ReadLong(0x80) & 0xff);
    }

    [Fact]
    public void SegaSingleInstructionLoopCopiesTwelveWords()
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        scu.WriteLong(0x88, 0);
        for (uint value = 1; value <= 12; value++)
            scu.WriteLong(0x8c, value);
        ScuDspTestState.Program(scu, 0x1c00, 0x1d00, 0x1a0b, 0xe8000000, 0x3104, 0xf8000000);
        scu.Execute(512);
        scu.WriteLong(0x88, 1u << 6);
        for (uint value = 1; value <= 12; value++)
            Assert.Equal(value, scu.ReadLong(0x8c));
    }

    [Fact]
    public void ParallelReadsIncrementOneBankOnceAndMultiplyFeedsTheNextInstruction()
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        scu.WriteLong(0x88, 0);
        scu.WriteLong(0x8c, 4);
        ScuDspTestState.Program(scu, (4u << 23) | (4u << 20) | (4u << 17) | (4u << 14), 2u << 23, (6u << 26) | (2u << 17), 0xf0000000);
        scu.Execute(16);
        object state = ScuDspTestState.Registers(scu);
        Assert.Equal(4, (int)state.GetType().GetField("RX")!.GetValue(state)!);
        Assert.Equal(4, (int)state.GetType().GetField("RY")!.GetValue(state)!);
        Assert.Equal(1, (int)(byte)state.GetType().GetField("CT0")!.GetValue(state)!);
        Assert.Equal(16L, ScuDspTestState.Value(scu, "AC"));
    }

    [Fact]
    public void ImmediateWritesSignExtendAndHonorTheTwelveBitLoopCounter()
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        ScuDspTestState.Program(scu, 0x95ffffff, 0xa9ffffff, 0xf0000000);
        scu.Execute(8);
        Assert.Equal(-1L, ScuDspTestState.Value(scu, "P"));
        object state = ScuDspTestState.Registers(scu);
        Assert.Equal((ushort)0xfff, (ushort)state.GetType().GetField("LOP")!.GetValue(state)!);
    }

    [Fact]
    public void OddHostBudgetsPreserveTheHalfFrequencyDspClock()
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        ScuDspTestState.Program(scu, 0, 0xf0000000);
        scu.Execute(1);
        object state = ScuDspTestState.Registers(scu);
        Assert.Equal((byte)0, (byte)state.GetType().GetField("PC")!.GetValue(state)!);
        scu.Execute(1);
        state = ScuDspTestState.Registers(scu);
        Assert.Equal((byte)1, (byte)state.GetType().GetField("PC")!.GetValue(state)!);
        scu.Execute(2);
        Assert.Equal(0u, scu.ReadLong(0x80) & 0x10000);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void NzsRequiresBothFlagsClearForImmediateAndDelayedJump(bool zero, bool sign)
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        uint flags = (zero ? 1u << 21 : 0) | (sign ? 1u << 22 : 0);
        ScuDspTestState.SetFlags(scu, flags);
        ScuDspTestState.Program(scu, 0x90000000u | (1u << 25) | (3u << 19) | 7, 0xf0000000);
        scu.Execute(8);
        object state = ScuDspTestState.Registers(scu);
        Assert.Equal(!zero && !sign ? 7 : 0, (int)state.GetType().GetField("RX")!.GetValue(state)!);
        scu.Reset();
        ScuDspTestState.SetFlags(scu, flags);
        ScuDspTestState.Program(scu, 0xd0000000u | (0x43u << 19) | 3, 0x90000001, 0x90000002, 0xf0000000);
        scu.Execute(16);
        state = ScuDspTestState.Registers(scu);
        Assert.Equal(!zero && !sign ? 1 : 2, (int)state.GetType().GetField("RX")!.GetValue(state)!);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void ArithmeticWithoutOverflowClearsThePreviousOverflowFlag(int operation)
    {
        using var scu = new Scu(new ScuTestBus(), false);
        scu.Reset();
        ScuDspTestState.SetFlags(scu, 1u << 19);
        ScuDspTestState.Program(scu, (uint)operation << 26);
        scu.Execute(2);
        Assert.Equal(0u, scu.ReadLong(0x80) & (1u << 19));
    }
}
