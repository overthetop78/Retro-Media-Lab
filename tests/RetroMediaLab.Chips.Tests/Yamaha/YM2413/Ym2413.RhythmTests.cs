using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(4)] [InlineData(8)] [InlineData(16)]
    public void RhythmVoicesProduceAudio(int voice)
    {
        var chip=new Chip.Sample();Configure(chip);chip.Write(0,0x0e);chip.Write(1,(uint)(0x20|voice));
        int[] pcm=new int[8192];chip.Update(pcm,4096);Assert.Contains(pcm,v=>v!=0);
    }
}

