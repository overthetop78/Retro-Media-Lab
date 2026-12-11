using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Diagnostics;
using static RetroMediaLab.Chips.Tests.Controllers.Sanyo.Lc8951SectorFixture;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951ContextDecoderTests
{
    [Theory]
    [InlineData(0)] [InlineData(1)]
    public void PendingCorrectionRestoresDataStatusesInterruptAndDeadlineExactly(int profile)
    {
        var rig = new Rig(profile); rig.Bus.Sector[100] ^= 0x55; rig.Input();
        byte[] checkpoint = rig.Save();
        rig.Finish(); byte[] expected = rig.Save(); byte[] output = rig.Output();
        var restored = new Rig(profile); restored.Chip.LoadContext(checkpoint);
        restored.Finish();
        Assert.Equal(output, restored.Output());
        Assert.Equal(expected, restored.Save());
        Assert.Equal(rig.Bus.Interrupts, restored.Bus.Interrupts);
    }

    [Fact]
    public void InvalidPhaseAndDeadlineAndOldVersionAreRejectedWithoutMutation()
    {
        var rig = new Rig(); rig.Input(); byte[] valid = rig.Save();
        Reject(data => data[DecoderContextStart + 3] = 10);
        Reject(data => data[DecoderContextStart + 1] = 255);
        Reject(data => data[DecoderContextStart + 2] = 255);
        Reject(data => data[DecoderContextStart + 7] = 16);
        Reject(data => BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(DecoderContextStart + 16), -1));
        Reject(data => data[RetroMediaLab.Chips.Controllers.Sanyo.LC8951.Lc8951.LegacyContextSize + 4] = 1);
        void Reject(Action<byte[]> change)
        {
            byte[] invalid = (byte[])valid.Clone(); change(invalid);
            Assert.False(rig.Chip.CanLoadContext(invalid));
            Assert.Equal(ChipError.InvalidContext, Assert.Throws<ChipException>(() => rig.Chip.LoadContext(invalid)).Error);
            Assert.Equal(valid, rig.Save());
        }
    }

    [Fact]
    public void RebaseKeepsThePendingOperationAtTheSameRelativeDeadline()
    {
        var rig = new Rig(); rig.Input();
        rig.Chip.RebaseCycles(100); rig.Bus.Cycle -= 100;
        rig.Finish();
        Assert.Equal(Sector(1), rig.Output());
        Assert.Equal(1, rig.Bus.Interrupts);
    }
}
