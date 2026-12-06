using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(4)] [InlineData(8)] [InlineData(16)]
    public void RhythmVoicesProduceAudio(int voice)
    {
        var chip = new Chip.Sample(); chip.Reset();
        for (uint channel = 6; channel < 9; channel++)
        {
            Register(chip, 0x10 + channel, 0x80);
            Register(chip, 0x20 + channel, 0x05); // Frequency only: no melodic key.
            Register(chip, 0x30 + channel, 0);
        }
        Register(chip, 0x0e, 0x20);
        byte[] idle = new byte[Chip.Sample.ContextSize]; chip.SaveContext(idle);
        int[] silent = new int[8192]; chip.Update(silent, 4096);
        Assert.All(silent, value => Assert.Equal(0, value));
        chip.LoadContext(idle);
        Register(chip, 0x0e, (uint)(0x20 | voice));
        for (int channel = 0; channel < 9; channel++)
        for (int slot = 0; slot < 2; slot++)
        {
            bool expected = voice switch
            {
                1 => channel == 7 && slot == 0,
                2 => channel == 8 && slot == 1,
                4 => channel == 8 && slot == 0,
                8 => channel == 7 && slot == 1,
                16 => channel == 6,
                _ => false
            };
            Assert.Equal(expected ? 2u : 0u, Field<uint>(Operator(chip, channel, slot), "key"));
        }
        int[] pcm = new int[8192]; chip.Update(pcm, 4096);
        Assert.Contains(pcm, value => value != 0);
        Register(chip, 0x0e, 0x20);
        for (int channel = 6; channel < 9; channel++)
        for (int slot = 0; slot < 2; slot++)
            Assert.Equal(0u, Field<uint>(Operator(chip, channel, slot), "key"));
    }
}

