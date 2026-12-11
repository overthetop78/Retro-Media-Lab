using System;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    internal static byte ReadByteReversed(ReadOnlySpan<byte> memory, uint address) =>
        memory[BitConverter.IsLittleEndian ? memory.Length - (int)address - 1 : (int)address];

    internal static ushort ReadWordReversed(ReadOnlySpan<byte> memory, uint address) =>
        BitConverter.ToUInt16(memory[(BitConverter.IsLittleEndian ? memory.Length - (int)address - 2 : (int)address)..]);

    internal static uint ReadLongReversed(ReadOnlySpan<byte> memory, uint address) =>
        BitConverter.ToUInt32(memory[(BitConverter.IsLittleEndian ? memory.Length - (int)address - 4 : (int)address)..]);

    internal static void WriteByteReversed(Span<byte> memory, uint address, byte value) =>
        memory[BitConverter.IsLittleEndian ? memory.Length - (int)address - 1 : (int)address] = value;

    internal static void WriteWordReversed(Span<byte> memory, uint address, ushort value)
    {
        int offset = BitConverter.IsLittleEndian ? memory.Length - (int)address - 2 : (int)address;
        BitConverter.TryWriteBytes(memory.Slice(offset, sizeof(ushort)), value);
    }

    internal static void WriteLongReversed(Span<byte> memory, uint address, uint value)
    {
        int offset = BitConverter.IsLittleEndian ? memory.Length - (int)address - 4 : (int)address;
        BitConverter.TryWriteBytes(memory.Slice(offset, sizeof(uint)), value);
    }

}
