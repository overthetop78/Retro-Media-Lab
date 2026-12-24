using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void ResetReloadsUserInstrumentParametersWhenSelectionRemainsZero()
    {
        var chip = new Chip.Sample();
        chip.Reset();
        for (int channel = 0; channel < 9; channel++)
        for (int slot = 0; slot < 2; slot++)
        {
            Assert.Equal((byte)1, Field<byte>(Operator(chip, channel, slot), "mul"));
            Assert.Equal((byte)2, Field<byte>(Operator(chip, channel, slot), "KSR"));
        }
        Register(chip, 0x00, 0xFF);
        Register(chip, 0x01, 0xFF);
        Register(chip, 0x04, 0xF5);
        Assert.Equal((byte)30, Field<byte>(Operator(chip, 0, 0), "mul"));
        Assert.Equal(76u, Field<uint>(Operator(chip, 0, 0), "ar"));
        chip.Reset();
        for (int channel = 0; channel < 9; channel++)
        for (int slot = 0; slot < 2; slot++)
        {
            object op = Operator(chip, channel, slot);
            Assert.Equal((byte)1, Field<byte>(op, "mul"));
            Assert.Equal((byte)2, Field<byte>(op, "KSR"));
            Assert.Equal(0u, Field<uint>(op, "ar"));
            Assert.Equal(0u, Field<uint>(op, "dr"));
            Assert.Equal((byte)0, Field<byte>(op, "eg_type"));
        }
    }
    [Fact]
    public void ResetPreservesReferencePhaseLfoAndFeedbackButClearsEnvelopeAndKeys()
    {
        var chip = new Chip.Sample(); Configure(chip); chip.Update(new int[8192], 4096);
        byte[] before = new byte[Chip.Sample.ContextSize]; chip.SaveContext(before);
        chip.Reset();
        byte[] after = new byte[before.Length]; chip.SaveContext(after);
        Assert.Equal(before.AsSpan(1688, 16).ToArray(), after.AsSpan(1688, 16).ToArray());
        Assert.Equal(0u, Field<uint>(StateOf(chip), "eg_timer"));
        Assert.Equal(0u, Field<uint>(StateOf(chip), "eg_cnt"));
        Assert.Equal(1u, Field<uint>(StateOf(chip), "noise_rng"));
        for (int channel = 0; channel < 9; channel++)
        for (int slot = 0; slot < 2; slot++)
        {
            int offset = channel * 184 + slot * 84;
            Assert.Equal(before.AsSpan(offset + 16, 4).ToArray(), after.AsSpan(offset + 16, 4).ToArray());
            Assert.Equal(before.AsSpan(offset + 28, 8).ToArray(), after.AsSpan(offset + 28, 8).ToArray());
            object op = Operator(chip, channel, slot);
            Assert.Equal((byte)0, Field<byte>(op, "state"));
            Assert.Equal(127, Field<int>(op, "volume"));
            Assert.Equal(0u, Field<uint>(op, "key"));
        }
    }
    [Fact]
    public void ResetTraceAndInstancesAreIndependent()
    {
        var a=new Chip.Sample();var b=new Chip.Sample();var other=new Chip.Sample();Configure(a);Configure(b);Configure(other);
        int[] first=new int[256],second=new int[256];
        for(int i=0;i<16;i++)
        {
            a.Update(first,128);other.Write(0,0x0e);other.Write(1,(uint)i);other.Update(new int[64],32);
            b.Update(second,128);Assert.Equal(first,second);
        }
        a.Reset();b.Reset();a.Update(first,128);b.Update(second,128);Assert.Equal(first,second);
    }
    [Fact]
    public void ResetAfterSoundClearsKeysAndSilencesOutput()
    {
        var chip=new Chip.Sample();Configure(chip);chip.Update(new int[4096],2048);chip.Reset();
        for(int c=0;c<9;c++)for(int s=0;s<2;s++)Assert.Equal(0u,Field<uint>(Operator(chip,c,s),"key"));
        int[] output=new int[256];chip.Update(output,128);Assert.All(output,v=>Assert.Equal(0,v));
    }
}

public sealed partial class Ym2413CycleTests
{
    [Fact]
    public void ResetAndInstancesAreIndependent()
    {
        var a=new Chip.Cycle();var b=new Chip.Cycle();Configure(a);Configure(b);
        Assert.Equal(Render(a,2048),Render(b,2048));a.Reset(Chip.Cycle.Ym2413);b.Reset(Chip.Cycle.Ym2413);
        Assert.Equal(Render(a,128),Render(b,128));
    }
}

