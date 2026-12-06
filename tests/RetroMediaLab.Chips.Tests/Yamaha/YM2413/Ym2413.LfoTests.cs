using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void AmAndVibratoCountersAdvanceAtTheirNativeRates()
    {
        var chip=new Chip.Sample();Configure(chip);object state=StateOf(chip);
        uint am=Field<uint>(state,"lfo_am_cnt"),pm=Field<uint>(state,"lfo_pm_cnt");
        chip.Update(new int[128],64);
        Assert.Equal(am+(64u<<18),Field<uint>(state,"lfo_am_cnt"));
        Assert.Equal(pm+(64u<<14),Field<uint>(state,"lfo_pm_cnt"));
    }
}

