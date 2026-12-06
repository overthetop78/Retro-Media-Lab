using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Theory]
    [InlineData(1672, 0xffffffffu)]
    [InlineData(1676, 0xffffffffu)]
    [InlineData(1680, 1u)]
    [InlineData(1688, 0xffffffffu)]
    [InlineData(1692, 0xffffffffu)]
    [InlineData(1700, 0xffffffffu)]
    [InlineData(1708, 0xffffffffu)]
    [InlineData(1712, 0xffffffffu)]
    [InlineData(168, 0xffffffffu)]
    [InlineData(180, 0xffffffffu)]
    [InlineData(0, 0xffffffffu)]
    [InlineData(36, 0xffffffffu)]
    [InlineData(48, 0xffffffffu)]
    [InlineData(56, 0xffffffffu)]
    [InlineData(60, 0xffffffffu)]
    [InlineData(80, 2048u)]
    public void InvalidIndicesAndTimingAreRejectedWithoutMutation(int offset, uint value)
    {
        var chip = new Chip.Sample(); Configure(chip); chip.Update(new int[64], 32);
        byte[] before = new byte[Chip.Sample.ContextSize]; chip.SaveContext(before);
        byte[] invalid = (byte[])before.Clone();
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(invalid.AsSpan(offset), value);
        Assert.Throws<System.IO.InvalidDataException>(() => chip.LoadContext(invalid));
        byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
    }
    [Fact]
    public void InvalidEnvelopeTimerIsRejectedBeforeMutation()
    {
        var chip=new Chip.Sample();Configure(chip);chip.Update(new int[32],16);
        byte[] before=new byte[Chip.Sample.ContextSize];chip.SaveContext(before);
        byte[] invalid=(byte[])before.Clone();invalid.AsSpan(1680,4).Clear();
        Assert.Throws<System.IO.InvalidDataException>(()=>chip.LoadContext(invalid));
        byte[] after=new byte[before.Length];chip.SaveContext(after);Assert.Equal(before,after);
    }
    [Fact]
    public void LegacyFrequencyValuesRemainCanonicalAndAreIgnoredOnLoad()
    {
        var first=new Chip.Sample();var second=new Chip.Sample();Configure(first);Configure(second);
        byte[] context=new byte[Chip.Sample.ContextSize];first.SaveContext(context);
        context.AsSpan(1868,4096).Fill(0xff);first.LoadContext(context);
        int[] a=new int[256],b=new int[256];first.Update(a,128);second.Update(b,128);Assert.Equal(a,b);
        first.SaveContext(context);
        for (int i = 0; i < 1024; i++)
            Assert.Equal((uint)i << 12, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(context.AsSpan(1868 + i * 4)));
    }
}

public sealed partial class Ym2413CycleTests
{
    [Fact]
    public void PendingIoEnvelopeLfoRhythmAndRestoreRemainExact()
    {
        var chip=new Chip.Cycle();Configure(chip);Assert.Contains(Render(chip,8192),v=>v!=0);
        chip.Write(0,0x20);byte[] saved=new byte[Chip.Cycle.ContextSize];chip.SaveContext(saved);
        for(int repeat=0;repeat<3;repeat++)
        {
            Render(chip,3);chip.Write(1,5);int[] expected=Render(chip,2048);
            chip.LoadContext(saved);Render(chip,3);chip.Write(1,5);Assert.Equal(expected,Render(chip,2048));chip.LoadContext(saved);
        }
        Assert.Throws<ArgumentException>(()=>chip.LoadContext(new byte[Chip.Cycle.ContextSize-1]));
    }
    [Fact]
    public void ConstructorIsReadyAndInvalidVariantsDoNotMutateState()
    {
        var chip=new Chip.Cycle();Render(chip,18);
        byte[] before=new byte[Chip.Cycle.ContextSize];chip.SaveContext(before);
        Assert.Throws<ArgumentOutOfRangeException>(()=>chip.Reset(3));
        byte[] invalid=(byte[])before.Clone();System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(invalid,3);
        Assert.Throws<System.IO.InvalidDataException>(()=>chip.LoadContext(invalid));
        byte[] after=new byte[before.Length];chip.SaveContext(after);Assert.Equal(before,after);
    }
}

