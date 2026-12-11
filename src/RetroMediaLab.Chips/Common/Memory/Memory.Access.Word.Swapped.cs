using System;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    public static byte ReadByteWordSwapped(ReadOnlySpan<byte> memory, uint address) =>
        memory[(int)(BitConverter.IsLittleEndian ? address ^ 1 : address)];

    public static ushort ReadWordWordSwapped(ReadOnlySpan<byte> memory, uint address) =>
        BitConverter.ToUInt16(memory[(int)address..]);

    public static uint ReadLongWordSwapped(ReadOnlySpan<byte> memory, uint address)
    {
        uint value = BitConverter.ToUInt32(memory[(int)address..]);
        return BitConverter.IsLittleEndian ? (value << 16) | (value >> 16) : value;
    }

    public static void WriteByteWordSwapped(Span<byte> memory, uint address, byte value) =>
        memory[(int)(BitConverter.IsLittleEndian ? address ^ 1 : address)] = value;

    public static void WriteWordWordSwapped(Span<byte> memory, uint address, ushort value) =>
        BitConverter.TryWriteBytes(memory.Slice((int)address, sizeof(ushort)), value);

    public static void WriteLongWordSwapped(Span<byte> memory, uint address, uint value)
    {
        if (BitConverter.IsLittleEndian)
            value = (value << 16) | (value >> 16);
        BitConverter.TryWriteBytes(memory.Slice((int)address, sizeof(uint)), value);
    }

}
