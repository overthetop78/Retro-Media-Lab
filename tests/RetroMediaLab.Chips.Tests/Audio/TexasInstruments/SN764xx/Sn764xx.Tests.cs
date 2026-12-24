using System.Reflection;
using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Enums;
namespace RetroMediaLab.Chips.Tests.Audio.TexasInstruments;
public sealed class Sn764xxTests
{
    private static int[] Values(Sn764xx chip, string name) => (int[])typeof(Sn764xx).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(chip)!;
    private static Sn764xx Create(Sn764xxProfile type, out BandLimitedBuffer buffer)
    {
        buffer = new(2048); buffer.SetRates(53693175, 44100);
        var chip = new Sn764xx(buffer, type, 15); chip.Reset(); chip.Configure(0, 100, 0xff); return chip;
    }
    [Theory]
    [InlineData(Sn764xxProfile.Discrete)]
    [InlineData(Sn764xxProfile.Integrated)]
    public void RegistersKeepHardwareValuesAndConfigureUsesAllSixteenAttenuations(Sn764xxProfile type)
    {
        var chip = Create(type, out _);
        int[] amplitudes = [2800, 2224, 1766, 1403, 1114, 885, 703, 558, 443, 352, 280, 222, 176, 140, 111, 0];
        for (int channel = 0; channel < 4; channel++)
        {
            Assert.Equal(15, Values(chip, "_registers")[channel * 2 + 1]);
            for (int attenuation = 0; attenuation < 16; attenuation++)
            {
                chip.Write(0, (uint)(0x90 | channel * 32 | attenuation));
                Assert.Equal(attenuation, Values(chip, "_registers")[channel * 2 + 1]);
                chip.Configure(0, 100, 0xff);
                Assert.Equal(amplitudes[attenuation], Values(chip, "_channelOutput")[channel * 2]);
                Assert.Equal(amplitudes[attenuation], Values(chip, "_channelOutput")[channel * 2 + 1]);
                chip.Write(0, (uint)(0x70 | attenuation));
                Assert.Equal(attenuation, Values(chip, "_registers")[channel * 2 + 1]);
            }
            chip.Write(0, (uint)(0x90 | channel * 32 | 15));
        }
        for (int channel = 0; channel < 3; channel++)
        {
            chip.Write(0, (uint)(0x80 | channel * 32 | 0x0b)); chip.Write(0, 0x2a);
            Assert.Equal(0x2ab, Values(chip, "_registers")[channel * 2]);
        }
    }
    [Theory]
    [InlineData(Sn764xxProfile.Discrete)]
    [InlineData(Sn764xxProfile.Integrated)]
    public void NoiseRegisterIgnoresUnwiredBitsInLatchAndContinuation(Sn764xxProfile type)
    {
        var chip = Create(type, out _);
        for (uint noise = 0; noise < 8; noise++)
        {
            chip.Write(0, 0xe8 | noise); Assert.Equal((int)noise, Values(chip, "_registers")[6]);
            chip.Write(0, 0x78 | noise); Assert.Equal((int)noise, Values(chip, "_registers")[6]);
        }
    }

    private static byte[] State(Sn764xx chip)
    {
        byte[] bytes = new byte[Sn764xx.ContextSize]; Assert.Equal(bytes.Length, chip.SaveContext(bytes)); return bytes;
    }
    private static byte[] State(BandLimitedBuffer buffer)
    {
        byte[] bytes = new byte[buffer.ContextSize]; buffer.SaveContext(bytes); return bytes;
    }
    private static short[] Finish(Sn764xx chip, BandLimitedBuffer buffer)
    {
        chip.EndFrame(896040); buffer.EndFrame(896040);
        short[] pcm = new short[buffer.SamplesAvailable * 2]; buffer.ReadSamples(pcm, pcm.Length / 2); return pcm;
    }
    [Theory]
    [InlineData(Sn764xxProfile.Discrete, false)] [InlineData(Sn764xxProfile.Discrete, true)]
    [InlineData(Sn764xxProfile.Integrated, false)] [InlineData(Sn764xxProfile.Integrated, true)]
    public void PendingDeltasAndPartialResamplerResumeExactlyWithoutInjection(Sn764xxProfile type, bool quality)
    {
        var chip = Create(type, out var buffer); chip.HighQuality = quality;
        chip.Write(0, 0x81); chip.Write(0, 1); chip.Write(0, 0x90);
        for (int round = 0; round < 3; round++)
        {
            chip.Write(10000, (uint)(0x92 + round));
            if (round == 0) Assert.Contains(Values(chip, "_channelDelta"), value => value != 0);
            byte[] saved = State(chip), savedAudio = State(buffer);
            Assert.True(chip.CanLoadContext(saved));
            var restored = Create(type, out var restoredBuffer); restored.HighQuality = quality;
            byte[] emptyAudio = State(restoredBuffer);
            restored.LoadContext(saved);
            Assert.Equal(emptyAudio, State(restoredBuffer)); // Loading hardware cannot inject an output delta.
            restoredBuffer.LoadContext(savedAudio);
            Assert.Equal(Finish(chip, buffer), Finish(restored, restoredBuffer));
            Assert.Equal(State(chip), State(restored));
            Assert.Equal(State(buffer), State(restoredBuffer));
        }
    }
    [Theory]
    [InlineData(Sn764xxProfile.Discrete)] [InlineData(Sn764xxProfile.Integrated)]
    public void InvalidContextIsRejectedBeforeHardwareOrBufferMutation(Sn764xxProfile type)
    {
        var chip = Create(type, out var buffer);
        chip.Write(0, 0x81); chip.Write(0, 1); chip.Write(0, 0x90); chip.Write(10000, 0x96);
        byte[] original = State(chip), audio = State(buffer);
        foreach ((int offset, int value) in new (int, int)[]
        {
            (0, 0), (4, 99), (8, 1), (12, -1), (16, 8), (20, 0), (20, 1 << 20),
            (24, 1024), (28, 16), (48, 8), (56, 0), (56, -1), (72, -1), (72, 10001), (88, 0), (104, -1)
        })
        {
            byte[] bad = (byte[])original.Clone();
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bad.AsSpan(offset), value);
            Assert.False(chip.CanLoadContext(bad));
            Assert.Throws<ArgumentException>(() => chip.LoadContext(bad));
            Assert.Equal(original, State(chip)); Assert.Equal(audio, State(buffer));
        }
        Assert.Throws<ArgumentException>(() => chip.LoadContext(original.AsSpan(0, original.Length - 1)));
        var other = Create(type == Sn764xxProfile.Discrete ? Sn764xxProfile.Integrated : Sn764xxProfile.Discrete, out _);
        Assert.False(other.CanLoadContext(original));
    }

    [Theory]
    [InlineData(Sn764xxProfile.Discrete, 0)] [InlineData(Sn764xxProfile.Discrete, 1)]
    [InlineData(Sn764xxProfile.Discrete, 2)] [InlineData(Sn764xxProfile.Discrete, 1023)]
    [InlineData(Sn764xxProfile.Integrated, 0)] [InlineData(Sn764xxProfile.Integrated, 1)]
    [InlineData(Sn764xxProfile.Integrated, 2)] [InlineData(Sn764xxProfile.Integrated, 1023)]
    public void BoundaryPeriodsKeepInternalClockAndPendingPhase(Sn764xxProfile type, int period)
    {
        var chip = Create(type, out _);
        chip.Write(0, (uint)(0x80 | (period & 15))); chip.Write(0, (uint)(period >> 4));
        int increment = (period == 0 ? type == Sn764xxProfile.Discrete ? 1024 : 1 : period) * 240;
        Assert.Equal(increment, Values(chip, "_frequencyIncrement")[0]);
        chip.EndFrame(1);
        Assert.Equal(1, Values(chip, "_polarity")[0]);
        Assert.Equal(increment - 1, Values(chip, "_frequencyCounter")[0]);
        chip.EndFrame((uint)(increment - 1)); chip.EndFrame(1);
        Assert.Equal(-1, Values(chip, "_polarity")[0]);
        int remaining = Values(chip, "_frequencyCounter")[0];
        chip.Write(0, 0x85); chip.Write(0, 1);
        Assert.Equal(remaining, Values(chip, "_frequencyCounter")[0]);
    }
    [Theory]
    [InlineData(Sn764xxProfile.Discrete)]
    [InlineData(Sn764xxProfile.Integrated)]
    public void GameGearStereoRoutesEachChannelIndependently(Sn764xxProfile type)
    {
        var chip = Create(type, out _);
        for (int channel = 0; channel < 4; channel++)
            chip.Write(0, (uint)(0x90 | channel * 32));

        for (int channel = 0; channel < 4; channel++)
        {
            foreach (int side in new[] { 0, 1 })
            {
                uint panning = 1u << (channel + (side == 0 ? 4 : 0));
                chip.Configure(0, 100, panning);
                for (int output = 0; output < 8; output++)
                    Assert.Equal(output == channel * 2 + side ? 2800 : 0,
                        Values(chip, "_channelOutput")[output]);
            }
        }
        chip.Configure(0, 100, 0);
        Assert.All(Values(chip, "_channelOutput"), value => Assert.Equal(0, value));
    }

    [Theory]
    [InlineData(Sn764xxProfile.Discrete)]
    [InlineData(Sn764xxProfile.Integrated)]
    public void NoiseModeThreeFollowsToneTwoPeriodWithoutResettingPendingDeadline(Sn764xxProfile type)
    {
        var chip = Create(type, out _);
        chip.Write(0, 0xc5); chip.Write(0, 1);
        chip.Write(0, 0xe7);
        Assert.Equal(Values(chip, "_frequencyIncrement")[2], Values(chip, "_frequencyIncrement")[3]);
        chip.EndFrame(1);
        int deadline = Values(chip, "_frequencyCounter")[3];
        chip.Write(0, 0xc9); chip.Write(0, 2);
        Assert.Equal(0x29 * 240, Values(chip, "_frequencyIncrement")[3]);
        Assert.Equal(deadline, Values(chip, "_frequencyCounter")[3]);
        chip.Write(0, 0xe4);
        chip.Write(0, 0xc1); chip.Write(0, 3);
        Assert.Equal(16 * 240, Values(chip, "_frequencyIncrement")[3]);
    }

    [Theory]
    [InlineData(Sn764xxProfile.Discrete, false, 15)]
    [InlineData(Sn764xxProfile.Discrete, true, 32767)]
    [InlineData(Sn764xxProfile.Integrated, false, 16)]
    [InlineData(Sn764xxProfile.Integrated, true, 57337)]
    public void CompleteNoiseCycleMatchesDeclaredPolynomial(Sn764xxProfile type, bool white, int period)
    {
        var chip = Create(type, out var output); chip.Write(0, white ? 0xe4u : 0xe0u); chip.Write(0, 0xf0);
        var reference = new BandLimitedBuffer(2048); reference.SetRates(53693175, 44100);
        Span<short> actualPcm = stackalloc short[32], expectedPcm = stackalloc short[32];
        int width = type == Sn764xxProfile.Discrete ? 14 : 15;
        int expected = 1 << width, seed = expected;
        var seen = new HashSet<int> { seed };
        for (int step = 1; step <= period; step++)
        {
            int feedback = white ? (expected ^ (expected >> (type == Sn764xxProfile.Discrete ? 1 : 3))) & 1 : expected & 1;
            int previous = expected & 1;
            expected = (expected >> 1) | (feedback << width);
            reference.AddDeltaFast(0, ((expected & 1) - previous) * 2800, ((expected & 1) - previous) * 2800);
            chip.EndFrame(7680); // One rising noise edge at date 0 of each interval.
            output.EndFrame(7680); reference.EndFrame(7680);
            int count = output.ReadSamples(actualPcm, output.SamplesAvailable);
            Assert.Equal(count, reference.ReadSamples(expectedPcm, reference.SamplesAvailable));
            Assert.True(actualPcm[..(count * 2)].SequenceEqual(expectedPcm[..(count * 2)]));
            int actual = (int)typeof(Sn764xx).GetField("_noiseShiftValue", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(chip)!;
            Assert.Equal(expected, actual);
            if (step < period) Assert.True(seen.Add(actual)); else Assert.Equal(seed, actual);
        }
        Assert.Equal(State(reference), State(output));

    }
}
