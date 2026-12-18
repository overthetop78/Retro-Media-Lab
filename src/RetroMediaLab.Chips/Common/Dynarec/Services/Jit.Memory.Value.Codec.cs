using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class MemoryValueCodec
    {
        internal static Slot Decode(ReadOnlySpan<byte> bytes, Access access)
        {
            Check(bytes.Length, access);
            bool big = access.Order == ByteOrder.Big;
            Slot value = default;
            value.Low = access.Bytes switch
            {
                sizeof(byte) => bytes[0],
                sizeof(ushort) => big ? BinaryPrimitives.ReadUInt16BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt16LittleEndian(bytes),
                sizeof(uint) => big ? BinaryPrimitives.ReadUInt32BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt32LittleEndian(bytes),
                sizeof(ulong) => big ? BinaryPrimitives.ReadUInt64BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                AllocationConstants.SlotBytes => big
                    ? BinaryPrimitives.ReadUInt64BigEndian(bytes.Slice(sizeof(ulong)))
                    : BinaryPrimitives.ReadUInt64LittleEndian(bytes),
                _ => throw new ArgumentException(IrErrors.Access)
            };
            if (access.Bytes == AllocationConstants.SlotBytes)
            {
                value.High = big ? BinaryPrimitives.ReadUInt64BigEndian(bytes)
                    : BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(sizeof(ulong)));
            }
            if (access.SignExtend)
            {
                value.Low = access.Bytes switch
                {
                    sizeof(byte) => unchecked((uint)(int)(sbyte)value.Low),
                    sizeof(ushort) => unchecked((uint)(int)(short)value.Low),
                    _ => throw new ArgumentException(IrErrors.Access)
                };
            }
            return value;
        }

        internal static void Encode(Slot value, Access access, Span<byte> bytes)
        {
            Check(bytes.Length, access);
            if (access.SignExtend)
                throw new ArgumentException(IrErrors.Access);
            bool big = access.Order == ByteOrder.Big;
            switch (access.Bytes)
            {
                case sizeof(byte):
                    bytes[0] = unchecked((byte)value.Low);
                    break;
                case sizeof(ushort):
                    if (big) BinaryPrimitives.WriteUInt16BigEndian(bytes, unchecked((ushort)value.Low));
                    else BinaryPrimitives.WriteUInt16LittleEndian(bytes, unchecked((ushort)value.Low));
                    break;
                case sizeof(uint):
                    if (big) BinaryPrimitives.WriteUInt32BigEndian(bytes, unchecked((uint)value.Low));
                    else BinaryPrimitives.WriteUInt32LittleEndian(bytes, unchecked((uint)value.Low));
                    break;
                case sizeof(ulong):
                    if (big) BinaryPrimitives.WriteUInt64BigEndian(bytes, value.Low);
                    else BinaryPrimitives.WriteUInt64LittleEndian(bytes, value.Low);
                    break;
                case AllocationConstants.SlotBytes:
                    if (big)
                    {
                        BinaryPrimitives.WriteUInt64BigEndian(bytes, value.High);
                        BinaryPrimitives.WriteUInt64BigEndian(bytes.Slice(sizeof(ulong)), value.Low);
                    }
                    else
                    {
                        BinaryPrimitives.WriteUInt64LittleEndian(bytes, value.Low);
                        BinaryPrimitives.WriteUInt64LittleEndian(bytes.Slice(sizeof(ulong)), value.High);
                    }
                    break;
                default:
                    throw new ArgumentException(IrErrors.Access);
            }
        }

        private static void Check(int length, Access access)
        {
            if (length != access.Bytes || (uint)access.Order > (uint)ByteOrder.Big)
                throw new ArgumentException(IrErrors.Access);
        }
    }
}
