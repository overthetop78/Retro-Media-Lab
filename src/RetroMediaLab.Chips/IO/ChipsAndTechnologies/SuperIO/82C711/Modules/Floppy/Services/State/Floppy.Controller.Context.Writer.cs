using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal ref struct FloppyControllerContextWriter(Span<byte> destination)
{
    private Span<byte> _remaining = destination;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(byte value)
    {
        _remaining[0] = value;
        _remaining = _remaining[1..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(bool value)
    {
        _remaining[0] = value ? (byte)1 : (byte)0;
        _remaining = _remaining[1..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(int value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(_remaining, value);
        _remaining = _remaining[4..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(_remaining, value);
        _remaining = _remaining[4..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(long value)
    {
        BinaryPrimitives.WriteInt64LittleEndian(_remaining, value);
        _remaining = _remaining[8..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(ulong value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(_remaining, value);
        _remaining = _remaining[8..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(ushort value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(_remaining, value);
        _remaining = _remaining[2..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(ReadOnlySpan<byte> values)
    {
        values.CopyTo(_remaining);
        _remaining = _remaining[values.Length..];
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(ReadOnlySpan<int> values)
    {
        if (BitConverter.IsLittleEndian) Write(MemoryMarshal.AsBytes(values));
        else foreach (int value in values) Write(value);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Write(ReadOnlySpan<long> values)
    {
        if (BitConverter.IsLittleEndian) Write(MemoryMarshal.AsBytes(values));
        else foreach (long value in values) Write(value);
    }

}
