using static RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Tests.Common.Dynarec;

public sealed class DynarecRegionRewriteTests
{
    private static RegionBuilder Create()
    {
        var builder = new RegionBuilder(new(new Guid("317ab76e-d44e-4323-8464-f3753304d852"), 1, 1, 1),
            default, 8, [new(0, 0, DataType.I32), new(1, 4, DataType.I32)]);
        builder.AddDependency(new(1, 0, 16, 1));
        return builder;
    }

    [Fact]
    public void FoldingOneEdgeRemovesOnlyItsPhiInputAndKeepsTheIndependentEntry()
    {
        var builder = Create();
        int start = builder.CreateBlock();
        int next = builder.CreateBlock();
        int join = builder.CreateBlock();
        int alternate = builder.CreateBlock();
        builder.AddEntry(new(12, 0, 0, 0), alternate);
        builder.SelectBlock(start);
        var condition = builder.Constant(DataType.I32, 1);
        builder.Branch(condition, next, join);
        builder.SelectBlock(next);
        var loaded = builder.Emit(IrOp.LoadState, DataType.I32, auxiliary: 0);
        builder.Jump(join);
        builder.SelectBlock(join);
        var merged = builder.Phi(DataType.I32, [new(start, condition), new(next, loaded)]);
        builder.Exit(ExitReason.Stop, builder.AddExit(default, [new(1, merged)], true));
        builder.SelectBlock(alternate);
        builder.Exit(ExitReason.Stop, builder.AddExit(default, [], true));
        IrRegion original = builder.Finish(start);

        IrRegion result = RegionOptimizer.Optimize(original, null);

        Assert.Equal(4, result.Blocks.Length);
        Assert.Equal(alternate, result.Entries[0].Block);
        Assert.Same(original.Blocks[alternate], result.Blocks[alternate]);
        Assert.Equal(TerminalKind.Jump, result.Blocks[start].Terminal.Kind);
        Assert.Equal(next, result.Blocks[start].Terminal.Taken);
        Assert.True(result.Blocks[start].Instructions.IsEmpty);
        var inputs = result.Blocks[join].Phis[0].Inputs;
        Assert.Equal(1, inputs.Length);
        Assert.Equal(new PhiInput(next, loaded), inputs[0]);
        Assert.Equal(TerminalKind.Branch, original.Blocks[start].Terminal.Kind);
        Assert.Equal(2, original.Blocks[join].Phis[0].Inputs.Length);
        Assert.Equal(new PhiInput(start, condition), original.Blocks[join].Phis[0].Inputs[0]);
    }

    [Fact]
    public void ConsecutiveGuardsKeepEachComparisonAndTheCorrectStateOnEachExit()
    {
        var builder = Create();
        int start = builder.CreateBlock();
        builder.SelectBlock(start);
        var lhs = builder.Emit(IrOp.LoadState, DataType.I32, auxiliary: 0);
        var rhs = builder.Emit(IrOp.LoadState, DataType.I32, auxiliary: 1);
        var first = builder.Emit(IrOp.LessUnsigned, DataType.I32, lhs, rhs);
        int lessExit = builder.AddExit(default, [new(0, lhs)], true);
        builder.Effect(IrOp.Guard, first, Value.None, Value.None, (ulong)ExitReason.Stop, auxiliary: lessExit);
        var second = builder.Emit(IrOp.Equal, DataType.I32, lhs, builder.Constant(DataType.I32, 7));
        int equalExit = builder.AddExit(default, [new(0, rhs)], true);
        builder.Effect(IrOp.Guard, second, Value.None, Value.None, (ulong)ExitReason.Stop, auxiliary: equalExit);
        int success = builder.AddExit(default, [], true);
        builder.Exit(ExitReason.Stop, success);
        IrRegion original = builder.Finish(start);
        var instructions = original.Blocks[start].Instructions.ToArray();

        IrRegion result = RegionOptimizer.Optimize(original, null);

        var low = result.Blocks[start];
        var high = result.Blocks[low.Terminal.Taken];
        Assert.Equal(IrOp.LessUnsigned, low.Instructions[^1].Op);
        Assert.Equal(IrOp.Equal, high.Instructions[^1].Op);
        Assert.Equal(low.Instructions[^1].Result, low.Terminal.Condition);
        Assert.Equal(high.Instructions[^1].Result, high.Terminal.Condition);
        Assert.Equal(lessExit, result.Blocks[low.Terminal.NotTaken].Terminal.ExitMap);
        Assert.Equal(equalExit, result.Blocks[high.Terminal.NotTaken].Terminal.ExitMap);
        Assert.Equal(success, result.Blocks[high.Terminal.Taken].Terminal.ExitMap);
        Assert.Equal(lhs, result.Exits[lessExit].Bindings[0].Value);
        Assert.Equal(rhs, result.Exits[equalExit].Bindings[0].Value);
        Assert.Equal(instructions, original.Blocks[start].Instructions.ToArray());
    }
}
