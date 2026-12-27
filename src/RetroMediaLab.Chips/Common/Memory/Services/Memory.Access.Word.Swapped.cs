using System;

namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    public static byte ReadByteWordSwapped(ReadOnlySpan<byte> memory, uint address) =>
        memory[(int)(BitConverter.IsLittleEndian ? address ^ ChipMemoryConstants.WordSwappedByteMask : address)];

    public static ushort ReadWordWordSwapped(ReadOnlySpan<byte> memory, uint address) =>
        BitConverter.ToUInt16(memory[(int)address..]);

    public static uint ReadLongWordSwapped(ReadOnlySpan<byte> memory, uint address)
    {
        uint value = BitConverter.ToUInt32(memory[(int)address..]);
        return BitConverter.IsLittleEndian ? (value << ChipMemoryConstants.WordBits) | (value >> ChipMemoryConstants.WordBits) : value;
    }

    public static void WriteByteWordSwapped(Span<byte> memory, uint address, byte value) =>
        memory[(int)(BitConverter.IsLittleEndian ? address ^ ChipMemoryConstants.WordSwappedByteMask : address)] = value;

    public static void WriteWordWordSwapped(Span<byte> memory, uint address, ushort value) =>
        BitConverter.TryWriteBytes(memory.Slice((int)address, sizeof(ushort)), value);

    public static void WriteLongWordSwapped(Span<byte> memory, uint address, uint value)
    {
        if (BitConverter.IsLittleEndian)
            value = (value << ChipMemoryConstants.WordBits) | (value >> ChipMemoryConstants.WordBits);
        BitConverter.TryWriteBytes(memory.Slice((int)address, sizeof(uint)), value);
    }

}
