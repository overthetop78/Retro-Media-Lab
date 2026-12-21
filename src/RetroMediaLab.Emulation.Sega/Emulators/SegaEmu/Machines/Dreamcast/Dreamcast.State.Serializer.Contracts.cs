using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal enum DreamcastStateVersion : int
{
    V16 = 811,
    V17,
    V18,
    V19,
    V20,
    V21,
    V22,
    V23,
    V24,
    V25,
    V26,
    V27,
    V28,
    V29,
    V30,
    V31,
    V32,
    V33,
    V34,
    V35,
    V36,
    V37,
    V38,
    V39,
    V40,
    V41,
    V42,
    V43,
    V44,
    V45,
    V46,
    V47,
    V48,
    V49,
    V50,
    V51,
    V52,
    V53,
    V54,
    V55,
    V56,
    V57,
    V58,
    V59,
    V60,
    V61,
    V62,
    V63,
    V64,
    V65,
    V66,
    Current = V66,
    Next = Current + 1,
}

internal sealed class DreamcastStateException(string message) : Exception(message);

internal static partial class DreamcastStateSerializer
{
    internal static partial void Serialize(DreamcastEmulator machine, DreamcastStateWriter serializer);
    internal static partial void Deserialize(DreamcastEmulator machine, DreamcastStateDeserializer deserializer);
}

internal abstract class DreamcastStateBase(DreamcastStateBuffer buffer, bool rollback)
{
    internal long Size => Buffer.Position;
    internal bool Rollback { get; } = rollback;
    private protected DreamcastStateBuffer Buffer { get; } = buffer;
}

internal sealed partial class DreamcastStateDeserializer : DreamcastStateBase, IDisposable
{
    private DreamcastStateDeserializer(ReadOnlyMemory<byte> data, bool rollback, bool readOnly)
        : base(new DreamcastStateBuffer(data), rollback)
    {
        Reader = new BinaryReader(Buffer);
    }

    internal BinaryReader Reader { get; }
    internal DreamcastStateVersion Version { get; }

    internal void Deserialize<T>(out T value) where T : unmanaged
    {
        value = default;
        Deserialize(MemoryMarshal.CreateSpan(ref value, 1));
    }

    internal void Deserialize<T>(Span<T> data) where T : unmanaged =>
        Buffer.ReadExactly(MemoryMarshal.AsBytes(data));

    internal unsafe void Skip<T>(DreamcastStateVersion minVersion = DreamcastStateVersion.Next)
        where T : unmanaged => Skip(sizeof(T), minVersion);

    internal void Skip(long size, DreamcastStateVersion minVersion = DreamcastStateVersion.Next)
    {
        if (Version < minVersion)
            Buffer.Skip(size, validate: true);
    }

    public void Dispose() => Reader.Dispose();
}

internal sealed partial class DreamcastStateWriter : DreamcastStateBase, IDisposable
{
    private DreamcastStateWriter(Memory<byte>? data, long limit, bool rollback, bool writeOnly)
        : base(new DreamcastStateBuffer(data, limit), rollback)
    {
        Writer = new BinaryWriter(Buffer);
        DryRun = data is null;
    }

    internal BinaryWriter Writer { get; }
    internal bool DryRun { get; }

    internal void Serialize<T>(in T value) where T : unmanaged =>
        Serialize(MemoryMarshal.CreateReadOnlySpan(in value, 1));

    internal void Serialize<T>(ReadOnlySpan<T> data) where T : unmanaged =>
        Buffer.Write(MemoryMarshal.AsBytes(data));

    internal unsafe void Skip<T>() where T : unmanaged => Skip(sizeof(T));

    internal void Skip(long size) => Buffer.Skip(size, validate: false);

    public void Dispose() => Writer.Dispose();
}

internal sealed class DreamcastStateBuffer : Stream
{
    private readonly ReadOnlyMemory<byte> _input;
    private readonly Memory<byte>? _output;
    private readonly long _limit;
    private readonly bool _reading;
    private long _size;

    internal DreamcastStateBuffer(ReadOnlyMemory<byte> input)
    {
        _input = input;
        _limit = input.Length;
        _reading = true;
    }

    internal DreamcastStateBuffer(Memory<byte>? output, long limit)
    {
        _output = output;
        _limit = limit;
    }

    public override bool CanRead => _reading;
    public override bool CanSeek => true;
    public override bool CanWrite => !_reading;
    public override long Length => _reading ? _limit : _size;

    public override long Position
    {
        get => _size;
        set => Seek(value, SeekOrigin.Begin);
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> destination)
    {
        if (!_reading)
            throw new NotSupportedException();
        CheckLimit(destination.Length);
        _input.Span.Slice((int)_size, destination.Length).CopyTo(destination);
        _size += destination.Length;
        return destination.Length;
    }

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> source)
    {
        if (_reading)
            throw new NotSupportedException();
        CheckLimit(source.Length);
        if (_output is { } output)
            source.CopyTo(output.Span.Slice((int)_size, source.Length));
        _size += source.Length;
    }

    internal void Skip(long count, bool validate)
    {
        if (validate)
            CheckLimit(count);
        _size += count;
    }

    private void CheckLimit(long count)
    {
        if (count <= _limit - _size)
            return;
        if (_reading)
        {
            Debug.WriteLine($"Savestate overflow: current {_size} limit {_limit} sz {count}");
            throw new DreamcastStateException("Invalid savestate");
        }
        Debug.WriteLine($"Serializer overflow: current {_size} limit {_limit} sz {count}");
        throw new DreamcastStateException("Serializer buffer overflow");
    }

    public override void Flush() { }

    public override long Seek(long offset, SeekOrigin origin)
    {
        long basis = origin switch
        {
            SeekOrigin.Begin => 0,
            SeekOrigin.Current => _size,
            SeekOrigin.End => Length,
            _ => throw new ArgumentOutOfRangeException(nameof(origin)),
        };
        long position = checked(basis + offset);
        if (position < _size || position > _limit)
            throw new IOException("Invalid savestate position.");
        if (position > _size && _output is { } output)
            output.Span.Slice((int)_size, checked((int)(position - _size))).Clear();
        _size = position;
        return _size;
    }

    public override void SetLength(long value) => throw new NotSupportedException();
}
