using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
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

