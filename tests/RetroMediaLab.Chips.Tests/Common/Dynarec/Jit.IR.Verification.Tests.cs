using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Tests.Common.Dynarec;

public sealed class IrVerificationTests
{
    [Fact]
    public void FloatingStatusClearCanPrecedeAStatusRead()
    {
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint));
        builder.Checkpoint(0, 0);
        builder.ClearFloatingStatus();
        var status = builder.ReadFloatingStatus();
        builder.StoreState(0, status);
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));

        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);

        var clear = Assert.Single(block.Instructions, node => node.Op == J.IrOp.ClearFloatingStatus);
        Assert.True(clear.Result.IsNone);
        J.Verify(block);
    }
}
