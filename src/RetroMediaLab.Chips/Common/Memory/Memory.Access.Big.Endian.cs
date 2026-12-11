using System;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    public static byte ReadByteBigEndian(ReadOnlySpan<byte> memory, uint address) => memory[(int)address];
    public static ushort ReadWordBigEndian(ReadOnlySpan<byte> memory, uint address) =>
        BinaryPrimitives.ReadUInt16BigEndian(memory[(int)address..]);
    public static uint ReadLongBigEndian(ReadOnlySpan<byte> memory, uint address) =>
        BinaryPrimitives.ReadUInt32BigEndian(memory[(int)address..]);

    public static void WriteByteBigEndian(Span<byte> memory, uint address, byte value) => memory[(int)address] = value;
    public static void WriteWordBigEndian(Span<byte> memory, uint address, ushort value) =>
        BinaryPrimitives.WriteUInt16BigEndian(memory[(int)address..], value);
    public static void WriteLongBigEndian(Span<byte> memory, uint address, uint value) =>
        BinaryPrimitives.WriteUInt32BigEndian(memory[(int)address..], value);

}
