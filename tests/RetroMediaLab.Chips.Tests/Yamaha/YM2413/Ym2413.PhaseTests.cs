using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void FrequencyBlockAndMultiplierDrivePhaseExactly()
    {
        var chip=new Chip.Sample();chip.Reset();
        foreach(var c in new (uint R,uint V)[]{(0,1),(1,1),(4,0xff),(5,0xff),(6,0),(7,0),(0x30,0),(0x10,0x80),(0x20,0x17)})Register(chip,c.R,c.V);
        chip.Update(new int[64],32);object op=Operator(chip,0,1);
        uint phase=Field<uint>(op,"phase"),frequency=Field<uint>(op,"freq");
        chip.Update(new int[2],1);Assert.Equal(unchecked(phase+frequency),Field<uint>(op,"phase"));
        Register(chip,1,2);Assert.Equal(frequency*2,Field<uint>(op,"freq"));
        Register(chip,0x20,0x19);Assert.Equal(frequency*4,Field<uint>(op,"freq"));
    }
}

