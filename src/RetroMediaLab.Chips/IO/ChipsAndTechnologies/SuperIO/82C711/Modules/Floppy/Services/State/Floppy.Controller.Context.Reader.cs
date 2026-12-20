using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal ref struct FloppyControllerContextReader(ReadOnlySpan<byte> source)
{
    private ReadOnlySpan<byte> _remaining = source;
    internal int Remaining => _remaining.Length;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ReadOnlySpan<byte> ReadBytes(int count)
    {
        if ((uint)count > (uint)_remaining.Length) throw new EndOfStreamException("Truncated UPD765 context.");
        var result = _remaining[..count];
        _remaining = _remaining[count..];
        return result;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte ReadByte()
    {
        if (_remaining.Length < 1) throw new EndOfStreamException("Truncated UPD765 context.");
        byte value = _remaining[0];
        _remaining = _remaining[1..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool ReadBoolean()
    {
        if (_remaining.Length < 1) throw new EndOfStreamException("Truncated UPD765 context.");
        bool value = _remaining[0] != 0;
        _remaining = _remaining[1..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int ReadInt32()
    {
        if (_remaining.Length < 4) throw new EndOfStreamException("Truncated UPD765 context.");
        int value = BinaryPrimitives.ReadInt32LittleEndian(_remaining);
        _remaining = _remaining[4..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal uint ReadUInt32()
    {
        if (_remaining.Length < 4) throw new EndOfStreamException("Truncated UPD765 context.");
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(_remaining);
        _remaining = _remaining[4..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal long ReadInt64()
    {
        if (_remaining.Length < 8) throw new EndOfStreamException("Truncated UPD765 context.");
        long value = BinaryPrimitives.ReadInt64LittleEndian(_remaining);
        _remaining = _remaining[8..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ulong ReadUInt64()
    {
        if (_remaining.Length < 8) throw new EndOfStreamException("Truncated UPD765 context.");
        ulong value = BinaryPrimitives.ReadUInt64LittleEndian(_remaining);
        _remaining = _remaining[8..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ushort ReadUInt16()
    {
        if (_remaining.Length < 2) throw new EndOfStreamException("Truncated UPD765 context.");
        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(_remaining);
        _remaining = _remaining[2..];
        return value;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal FloppyControllerContextValues<T> ReadValues<T>(int count) where T : unmanaged =>
        new(ReadBytes(checked(count * Unsafe.SizeOf<T>())));
}

// Views borrow the original context until validation and restore have completed.
internal readonly ref struct FloppyControllerContextValues<T>(ReadOnlySpan<byte> bytes) where T : unmanaged
{
    private readonly ReadOnlySpan<byte> _bytes = bytes;
    internal int Length => _bytes.Length / Unsafe.SizeOf<T>();
    internal T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            var bytes = _bytes.Slice(checked(index * Unsafe.SizeOf<T>()), Unsafe.SizeOf<T>());
            if (typeof(T) == typeof(byte)) { byte value = bytes[0]; return Unsafe.As<byte, T>(ref value); }
            if (typeof(T) == typeof(bool)) { bool value = bytes[0] != 0; return Unsafe.As<bool, T>(ref value); }
            if (typeof(T) == typeof(int)) { int value = BinaryPrimitives.ReadInt32LittleEndian(bytes); return Unsafe.As<int, T>(ref value); }
            if (typeof(T) == typeof(long)) { long value = BinaryPrimitives.ReadInt64LittleEndian(bytes); return Unsafe.As<long, T>(ref value); }
            throw new InvalidOperationException("Unsupported context value type.");
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void CopyTo(Span<T> destination)
    {
        if (typeof(T) == typeof(bool))
        {
            var values = MemoryMarshal.Cast<T, bool>(destination);
            for (int i = 0; i < _bytes.Length; i++) values[i] = _bytes[i] != 0;
            return;
        }
        if (BitConverter.IsLittleEndian && typeof(T) != typeof(bool))
        {
            MemoryMarshal.Cast<byte, T>(_bytes).CopyTo(destination);
            return;
        }
        for (int i = 0; i < Length; i++) destination[i] = this[i];
    }
}
