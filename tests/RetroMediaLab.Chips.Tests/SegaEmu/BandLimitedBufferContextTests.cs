using System.Buffers.Binary;
using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class BandLimitedBufferContextTests
{
    [Theory]
    [InlineData(0, 44100)]
    [InlineData(-1, 44100)]
    [InlineData(double.NaN, 44100)]
    [InlineData(double.PositiveInfinity, 44100)]
    [InlineData(53693175, 0)]
    [InlineData(53693175, -1)]
    [InlineData(53693175, double.NaN)]
    [InlineData(53693175, double.PositiveInfinity)]
    [InlineData(double.Epsilon, double.MaxValue)]
    [InlineData(double.MaxValue, double.Epsilon)]
    public void InvalidRatesDoNotChangePendingAudio(double clockRate, double sampleRate)
    {
        var buffer = new BandLimitedBuffer(128);
        buffer.SetRates(53693175, 44100);
        buffer.AddDeltaFast(100, 10000, 20000);
        byte[] before = Save(buffer);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetRates(clockRate, sampleRate));
        Assert.Equal(before, Save(buffer));
    }

    [Fact]
    public void NegativeSampleDemandDoesNotChangePendingAudio()
    {
        var buffer = new BandLimitedBuffer(128);
        byte[] before = Save(buffer);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.ClocksNeeded(-1));
        Assert.Equal(before, Save(buffer));
    }

    private static byte[] Save(BandLimitedBuffer buffer)
    {
        byte[] state = new byte[buffer.ContextSize];
        Assert.Equal(state.Length, buffer.SaveContext(state));
        return state;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FullStateResumesEverySampleIncludingMixedInputs(bool mix)
    {
        var main = new BandLimitedBuffer(256);
        var other = new BandLimitedBuffer(256);
        main.SetRates(1234567, 44100); other.SetRates(1234567, 44100);
        main.AddDelta(3, 12000, -7000); other.AddDeltaFast(10, -4000, 9000);
        main.EndFrame(2000); other.EndFrame(2000);
        short[] prefix = new short[18];
        if (mix) main.MixSamples([other], prefix, 9); else main.ReadSamples(prefix, 9);
        main.AddDeltaFast(200, -3000, 1000);
        var restored = new BandLimitedBuffer(256);
        var restoredOther = new BandLimitedBuffer(256);
        byte[] state = Save(main), otherState = Save(other);
        restored.LoadContext(state); restoredOther.LoadContext(otherState);
        Assert.Equal(state, Save(restored));
        Assert.Equal(otherState, Save(restoredOther));
        main.AddDelta(300, 1000, -2000); restored.AddDelta(300, 1000, -2000);
        main.EndFrame(500); restored.EndFrame(500);
        other.EndFrame(500); restoredOther.EndFrame(500);
        Assert.Equal(main.SamplesAvailable, restored.SamplesAvailable);
        int count = main.SamplesAvailable;
        short[] expected = new short[count * 2], actual = new short[count * 2];
        if (mix)
        {
            main.MixSamples([other], expected, count);
            restored.MixSamples([restoredOther], actual, count);
        }
        else { main.ReadSamples(expected, count); restored.ReadSamples(actual, count); }
        Assert.Contains(expected, sample => sample != 0);
        Assert.Equal(expected, actual);
        Assert.Equal(Save(main), Save(restored));
        Assert.Equal(Save(other), Save(restoredOther));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 999)]
    [InlineData(8, 0)]
    [InlineData(16, ulong.MaxValue)]
    public void InvalidContextDoesNotMutateTheBuffer(int offset, ulong value)
    {
        var buffer = new BandLimitedBuffer(128);
        buffer.SetRates(53693175, 44100);
        buffer.AddDeltaFast(100, 10000, 20000);
        byte[] original = Save(buffer), invalid = (byte[])original.Clone();
        BinaryPrimitives.WriteUInt64LittleEndian(invalid.AsSpan(offset), value);
        Assert.False(buffer.CanLoadContext(invalid));
        Assert.Throws<ArgumentException>(() => buffer.LoadContext(invalid));
        Assert.Equal(original, Save(buffer));
    }
}
