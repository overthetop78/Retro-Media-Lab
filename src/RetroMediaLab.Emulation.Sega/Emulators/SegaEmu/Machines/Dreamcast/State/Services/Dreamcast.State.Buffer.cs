using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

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

    private void CheckLimit(long count)
    {
        if (count <= _limit - _size)
            return;
        if (_reading)
        {
            string message = DreamcastStateDiagnostics.ReadOverflow(_size, _limit, count);
            Debug.WriteLine(message);
            throw new DreamcastStateException(message);
        }
        string writeMessage = DreamcastStateDiagnostics.WriteOverflow(_size, _limit, count);
        Debug.WriteLine(writeMessage);
        throw new DreamcastStateException(writeMessage);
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
            throw new IOException(DreamcastStateDiagnostics.InvalidPosition);
        if (position > _size && _output is { } output)
            output.Span.Slice((int)_size, checked((int)(position - _size))).Clear();
        _size = position;
        return _size;
    }

    public override void SetLength(long value) => throw new NotSupportedException();
}
