using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.Services;

public sealed partial class Sn764xx
{
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        int offset = 0;
        WriteInt(state, ref offset, ContextSignature);
        WriteInt(state, ref offset, (int)_type);
        WriteInt(state, ref offset, _clockRatio);
        WriteInt(state, ref offset, _clocks);
        WriteInt(state, ref offset, _latch);
        WriteInt(state, ref offset, _noiseShiftValue);
        WriteArray(state, ref offset, _registers);
        WriteArray(state, ref offset, _frequencyIncrement);
        WriteArray(state, ref offset, _frequencyCounter);
        WriteArray(state, ref offset, _polarity);
        WriteArray(state, ref offset, _channelOutput);
        WriteArray(state, ref offset, _channelDelta);
        return offset;
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize || At(state, 0) != ContextSignature
            || At(state, ContextTypeOffset) != (int)_type || At(state, ContextClockRatioOffset) != _clockRatio)
            return false;
        int clocks = At(state, ContextClocksOffset), latch = At(state, ContextLatchOffset), shift = At(state, ContextNoiseOffset);
        if (clocks < 0 || (uint)clocks > _maximumFrameTimestamp + (uint)_clockRatio - 1 || (uint)latch > RegisterSelectMask || shift <= 0 || shift >= 1 << (_noiseShiftWidth + 1))
            return false;
        for (int i = 0; i < RegisterCount; i++)
        {
            int maximum = (i & 1) != 0 ? AttenuationMask : i == NoiseControlRegisterIndex ? NoiseControlMask : TonePeriodMask;
            if ((uint)At(state, RegistersOffset + i * sizeof(int)) > maximum) return false;
        }
        for (int i = 0; i < ChannelCount; i++)
        {
            long expected;
            if (i < ToneChannelCount)
            {
                int period = At(state, RegistersOffset + i * RegistersPerChannel * sizeof(int));
                expected = period == 0 ? _zeroFrequencyIncrement : (long)period * _clockRatio;
            }
            else
            {
                int mode = At(state, RegistersOffset + NoiseControlRegisterIndex * sizeof(int)) & NoiseRateMask;
                expected = mode == ToneLinkedNoiseRate ? At(state, IncrementsOffset + (ToneChannelCount - 1) * sizeof(int)) : (long)(FixedNoisePeriod << mode) * _clockRatio;
            }
            int increment = At(state, IncrementsOffset + i * sizeof(int));
            int counter = At(state, CountersOffset + i * sizeof(int));
            int polarity = At(state, PolaritiesOffset + i * sizeof(int));
            long distance = (long)counter - clocks;
            if (increment <= 0 || increment != expected || distance < 0
                || distance > (long)MaximumTonePeriod * _clockRatio || distance % _clockRatio != 0
                || polarity is not (-1 or 1)) return false;
        }
        for (int i = 0; i < StereoValueCount; i++)
        {
            int output = At(state, OutputsOffset + i * sizeof(int));
            if (output < 0) return false;
            int channel = i / StereoChannelCount;
            bool high = channel < ToneChannelCount
                ? At(state, PolaritiesOffset + channel * sizeof(int)) > 0
                : (shift & NoiseOutputBit) != 0;
            int delta = At(state, DeltasOffset + i * sizeof(int));
            long previous = (high ? (long)output : 0) - delta;
            if (previous < 0 || previous > int.MaxValue) return false;
        }
        return true;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException(null, nameof(state));
        int offset = ContextClocksOffset;
        _clocks = ReadInt(state, ref offset);
        _latch = ReadInt(state, ref offset);
        _noiseShiftValue = ReadInt(state, ref offset);
        ReadArray(state, ref offset, _registers);
        ReadArray(state, ref offset, _frequencyIncrement);
        ReadArray(state, ref offset, _frequencyCounter);
        ReadArray(state, ref offset, _polarity);
        ReadArray(state, ref offset, _channelOutput);
        ReadArray(state, ref offset, _channelDelta);
        return offset;
    }

    private static int At(ReadOnlySpan<byte> state, int offset) => BinaryPrimitives.ReadInt32LittleEndian(state[offset..]);

    private static void WriteInt(Span<byte> target, ref int offset, int value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(target[offset..], value);
        offset += sizeof(int);
    }

    private static int ReadInt(ReadOnlySpan<byte> source, ref int offset)
    {
        int value = BinaryPrimitives.ReadInt32LittleEndian(source[offset..]);
        offset += sizeof(int);
        return value;
    }

    private static void WriteArray(Span<byte> target, ref int offset, int[] values)
    {
        foreach (int value in values) WriteInt(target, ref offset, value);
    }

    private static void ReadArray(ReadOnlySpan<byte> source, ref int offset, int[] values)
    {
        for (int i = 0; i < values.Length; i++) values[i] = ReadInt(source, ref offset);
    }

}
