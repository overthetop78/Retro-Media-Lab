using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Services;

internal sealed partial class Psg
{
    private const int ContextSignature = 0x31534750; // PSG1
    private const int RegistersOffset = 6 * sizeof(int);
    private const int IncrementsOffset = RegistersOffset + 8 * sizeof(int);
    private const int CountersOffset = IncrementsOffset + 4 * sizeof(int);
    private const int PolaritiesOffset = CountersOffset + 4 * sizeof(int);
    private const int OutputsOffset = PolaritiesOffset + 4 * sizeof(int);

    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("PSG context buffer is too small.", nameof(state));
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
            || At(state, 4) != (int)_type || At(state, 8) != _clockRatio)
            return false;
        int clocks = At(state, 12), latch = At(state, 16), shift = At(state, 20);
        if (clocks < 0 || (uint)latch > 7 || shift <= 0 || shift >= 1 << (_noiseShiftWidth + 1))
            return false;
        for (int i = 0; i < 8; i++)
        {
            int maximum = (i & 1) != 0 ? 15 : i == 6 ? 7 : 1023;
            if ((uint)At(state, RegistersOffset + i * 4) > maximum) return false;
        }
        for (int i = 0; i < 4; i++)
        {
            long expected;
            if (i < 3)
            {
                int period = At(state, RegistersOffset + i * 8);
                expected = period == 0 ? _zeroFrequencyIncrement : (long)period * _clockRatio;
            }
            else
            {
                int mode = At(state, RegistersOffset + 24) & 3;
                expected = mode == 3 ? At(state, IncrementsOffset + 8) : (long)(16 << mode) * _clockRatio;
            }
            int increment = At(state, IncrementsOffset + i * 4);
            int counter = At(state, CountersOffset + i * 4);
            int polarity = At(state, PolaritiesOffset + i * 4);
            long distance = (long)counter - clocks;
            if (increment <= 0 || increment != expected || distance < 0
                || distance > 1024L * _clockRatio || distance % _clockRatio != 0
                || polarity is not (-1 or 1)) return false;
        }
        for (int i = 0; i < 8; i++)
            if (At(state, OutputsOffset + i * 4) < 0) return false;
        return true;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException("Invalid PSG context.", nameof(state));
        int offset = 3 * sizeof(int);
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
        offset += 4;
    }

    private static int ReadInt(ReadOnlySpan<byte> source, ref int offset)
    {
        int value = BinaryPrimitives.ReadInt32LittleEndian(source[offset..]);
        offset += 4;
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
