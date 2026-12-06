using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void FeedbackAndWaveSelectionAffectTheGeneratedSignal()
    {
        int[] Run(uint waveFeedback)
        {
            var chip=new Chip.Sample();Configure(chip);Register(chip,0x0e,0);Register(chip,0x30,0);Register(chip,3,waveFeedback);
            int[] output=new int[4096];chip.Update(output,2048);return output;
        }
        Assert.False(Run(0).SequenceEqual(Run(0x1f)));
    }
}

