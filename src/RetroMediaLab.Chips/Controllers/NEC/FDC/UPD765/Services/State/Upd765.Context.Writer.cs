using System.Runtime.CompilerServices;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

internal ref struct Upd765ContextWriter(Span<byte> destination)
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
}
