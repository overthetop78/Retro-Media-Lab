using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
{


    public static bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize || state[0] != ContextVersion) return false;
        int position = ContextFieldsOffset;
        int head = ReadInt(state, ref position);
        int count = ReadInt(state, ref position);
        int phase = ReadInt(state, ref position);
        int control = BinaryPrimitives.ReadInt32LittleEndian(state[ContextControlOffset..]);
        int sampleRate = BinaryPrimitives.ReadInt32LittleEndian(state[ContextSampleRateOffset..]);
        uint clock = BinaryPrimitives.ReadUInt32LittleEndian(state[ContextMasterClockOffset..]);
        long tick = BinaryPrimitives.ReadInt64LittleEndian(state[ContextNextSampleTickOffset..]);
        return (uint)head < FifoCapacity && (uint)count <= FifoCapacity
            && phase >= (int)DecoderPhase.Start && phase <= (int)DecoderPhase.CountHeader
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextDecoderStateOffset..]) is >= 0 and < DecoderStateCount
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextNibblesOffset..]) is >= 0 and <= FixedBlockNibbles
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextSilenceOffset..]) is >= 0 and <= BlockParameterValueCount
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextRateOffset..]) is >= 0 and <= BlockParameterValueCount
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextHighNibbleOffset..]) is 0 or 1
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextInterruptOffset..]) is 0 or 1
            && (uint)control <= ushort.MaxValue
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextFilterOffset..]) == ((control >> FilterSelectionShift) & FilterSelectionMask)
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextGainOffset..]) == (GainLevelCount - (control & GainLevelMask)) * GainStep
            && sampleRate is > 0 and <= MaximumSampleRate && clock > 0 && tick >= 0
            && tick <= (long)uint.MaxValue * sampleRate + clock
            && BinaryPrimitives.ReadInt32LittleEndian(state[ContextStepSamplesOffset..]) == (int)(((long)sampleRate << SampleFractionBits) / AdpcmClock);
    }

    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        state[..ContextSize].Clear();
        state[0] = ContextVersion;
        _fifo.CopyTo(state[ContextFifoOffset..]);
        int position = ContextFieldsOffset;
        ReadOnlySpan<int> fields = stackalloc int[]
        {
            _head, _count, (int)_phase, _samplePosition, _sample, _decoderState,
            _nibbles, _silence, _rate, _high, _cache, _control,
            _irq ? 1 : 0, _lastOutput, (int)_filterMode, _gain, _sampleRate, _stepSamples
        };
        foreach (int value in fields) PutInt(state, ref position, value);
        BinaryPrimitives.WriteInt64LittleEndian(state[position..], _nextSampleTick);
        position += 8;
        PutInt(state, ref position, (int)_masterClock);
        foreach (int value in _x) PutInt(state, ref position, value);
        foreach (int value in _y) PutInt(state, ref position, value);
        return ContextSize;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException(null, nameof(state));
        state.Slice(ContextFifoOffset, FifoCapacity).CopyTo(_fifo);
        int position = ContextFieldsOffset;
        _head = ReadInt(state, ref position);
        _count = ReadInt(state, ref position);
        _phase = (DecoderPhase)ReadInt(state, ref position);
        _samplePosition = ReadInt(state, ref position);
        _sample = ReadInt(state, ref position);
        _decoderState = ReadInt(state, ref position);
        _nibbles = ReadInt(state, ref position);
        _silence = ReadInt(state, ref position);
        _rate = ReadInt(state, ref position);
        _high = ReadInt(state, ref position);
        _cache = ReadInt(state, ref position);
        _control = ReadInt(state, ref position);
        _irq = ReadInt(state, ref position) != 0;
        _lastOutput = ReadInt(state, ref position);
        _filterMode = (FilterMode)ReadInt(state, ref position);
        _gain = ReadInt(state, ref position);
        _sampleRate = ReadInt(state, ref position);
        _stepSamples = ReadInt(state, ref position);
        _nextSampleTick = BinaryPrimitives.ReadInt64LittleEndian(state[position..]);
        position += 8;
        _masterClock = (uint)ReadInt(state, ref position);
        for (int i = 0; i < FilterOrder; i++) _x[i] = ReadInt(state, ref position);
        for (int i = 0; i < FilterOrder; i++) _y[i] = ReadInt(state, ref position);
        ConfigureFilter();
        // The owner restores the borrowed output buffer, including its amplitude.
        _interrupt(_irq);
        return ContextSize;
    }

    private static void PutInt(Span<byte> state, ref int position, int value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(state[position..], value);
        position += 4;
    }
    private static int ReadInt(ReadOnlySpan<byte> state, ref int position)
    {
        int value = BinaryPrimitives.ReadInt32LittleEndian(state[position..]);
        position += 4;
        return value;
    }
}
