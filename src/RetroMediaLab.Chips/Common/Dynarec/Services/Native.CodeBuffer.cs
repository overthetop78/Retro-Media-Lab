using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal sealed class CodeBuffer : ICodeBuffer
    {
        private byte[] _bytes;
        public int Length { get; private set; }
        public ReadOnlySpan<byte> WrittenSpan => _bytes.AsSpan(0, Length);

        public CodeBuffer(int capacity = 256)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity);
            _bytes = new byte[capacity];
        }

        private Span<byte> Reserve(int count)
        {
            int end = checked(Length + count);
            if (end > _bytes.Length)
            {
                int capacity = (int)Math.Min(Array.MaxLength, Math.Max((long)end, Math.Max(16L, (long)_bytes.Length * 2)));
                if (capacity < end) throw new OutOfMemoryException();
                Array.Resize(ref _bytes, capacity);
            }
            Span<byte> result = _bytes.AsSpan(Length, count);
            Length = end;
            return result;
        }

        public void WriteByte(byte value) => Reserve(1)[0] = value;
        public void WriteUInt16(ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(Reserve(2), value);
        public void WriteUInt32(uint value) => BinaryPrimitives.WriteUInt32LittleEndian(Reserve(4), value);
        public void WriteUInt64(ulong value) => BinaryPrimitives.WriteUInt64LittleEndian(Reserve(8), value);
        public void Append(ReadOnlySpan<byte> bytes) => bytes.CopyTo(Reserve(bytes.Length));
        public void PatchUInt32(int offset, uint value) =>
            BinaryPrimitives.WriteUInt32LittleEndian(_bytes.AsSpan(0, Length).Slice(offset, 4), value);
        public byte[] ToArray() => WrittenSpan.ToArray();
    }
}
