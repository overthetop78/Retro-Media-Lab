using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void NoisePreservesTheOriginalSampleSequence()
    {
        var chip=new Chip.Sample();chip.Reset();
        foreach(uint expected in new uint[]{4194689u,6291777u,7340321u,7864593u,8126729u,8257797u,8323331u,8356096u})
        {chip.Update(new int[2],1);Assert.Equal(expected,Field<uint>(StateOf(chip),"noise_rng"));}
    }
}

public sealed partial class Ym2413CycleTests
{
    [Fact]
    public void NoisePreservesTheOriginalCycleSequence()
    {
        var chip=new Chip.Cycle();int previous=0;
        foreach(var point in new (int Clock,uint Noise)[]{(18,16416),(36,17440),(72,1066080),(256,3756079)})
        {
            Render(chip,point.Clock-previous);previous=point.Clock;
            object state=typeof(Chip.Cycle).GetField("_state",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(chip)!;
            Assert.Equal(point.Noise,Convert.ToUInt32(state.GetType().GetField("rm_noise")!.GetValue(state)));
        }
    }
}

