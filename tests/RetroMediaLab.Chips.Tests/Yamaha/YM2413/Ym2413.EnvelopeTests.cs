using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void KeyTransitionsTraverseAttackDecaySustainAndRelease()
    {
        var chip=new Chip.Sample();chip.Reset();
        foreach(var c in new (uint R,uint V)[]{(0,0x21),(1,0x21),(2,0),(3,0),(4,0xff),(5,0xff),(6,0x0f),(7,0x0f),(0x30,0),(0x10,0x80),(0x20,0x15)})Register(chip,c.R,c.V);
        object carrier=Operator(chip,0,1);Assert.Equal((byte)5,Field<byte>(carrier,"state"));
        int[] output=new int[2];chip.Update(output,1);Assert.Equal((byte)4,Field<byte>(carrier,"state"));
        chip.Update(output,1);Assert.Equal((byte)3,Field<byte>(carrier,"state"));
        chip.Update(output,1);Assert.Equal((byte)2,Field<byte>(carrier,"state"));
        chip.Update(new int[16],8);Assert.Equal(0,Field<int>(carrier,"volume"));
        Register(chip,0x20,5);Assert.Equal(0u,Field<uint>(carrier,"key"));Assert.Equal((byte)1,Field<byte>(carrier,"state"));
        chip.Update(new int[2048],1024);Assert.Equal((byte)0,Field<byte>(carrier,"state"));
    }
}

