using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Common.Resampling;

public sealed partial class BandLimitedBuffer
{
    private const uint ContextSignature = 0x31424c42;
    private const int ContextHeaderSize = 32;
    public int ContextSize => checked(ContextHeaderSize + _left.Length * 8);

    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("Resampler context buffer is too short.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, ContextSignature);
        BinaryPrimitives.WriteInt32LittleEndian(state[4..], _left.Length);
        BinaryPrimitives.WriteUInt64LittleEndian(state[8..], _factor);
        BinaryPrimitives.WriteUInt64LittleEndian(state[16..], _offset);
        BinaryPrimitives.WriteInt32LittleEndian(state[24..], _integratorLeft);
        BinaryPrimitives.WriteInt32LittleEndian(state[28..], _integratorRight);
        int offset = ContextHeaderSize;
        foreach (int value in _left) { BinaryPrimitives.WriteInt32LittleEndian(state[offset..], value); offset += 4; }
        foreach (int value in _right) { BinaryPrimitives.WriteInt32LittleEndian(state[offset..], value); offset += 4; }
        return offset;
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) =>
        state.Length >= ContextSize
        && BinaryPrimitives.ReadUInt32LittleEndian(state) == ContextSignature
        && BinaryPrimitives.ReadInt32LittleEndian(state[4..]) == _left.Length
        && BinaryPrimitives.ReadUInt64LittleEndian(state[8..]) != 0
        && (BinaryPrimitives.ReadUInt64LittleEndian(state[16..]) >> TimeBits) <= (ulong)(_left.Length - BufferExtra);

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException("Invalid resampler context.", nameof(state));
        _factor = BinaryPrimitives.ReadUInt64LittleEndian(state[8..]);
        _offset = BinaryPrimitives.ReadUInt64LittleEndian(state[16..]);
        _integratorLeft = BinaryPrimitives.ReadInt32LittleEndian(state[24..]);
        _integratorRight = BinaryPrimitives.ReadInt32LittleEndian(state[28..]);
        int offset = ContextHeaderSize;
        for (int i = 0; i < _left.Length; i++, offset += 4) _left[i] = BinaryPrimitives.ReadInt32LittleEndian(state[offset..]);
        for (int i = 0; i < _right.Length; i++, offset += 4) _right[i] = BinaryPrimitives.ReadInt32LittleEndian(state[offset..]);
        return offset;
    }
}
