using System.IO;
using Microsoft.Win32.SafeHandles;
using IMediaRandomAccessData = RetroMediaLab.MediaFileSystems.Interfaces.IMediaRandomAccessData;

namespace RetroMediaLab.MediaEngine.Images.Reading.Sources;

/// <summary>Reads bounded ranges from a file without retaining the complete media image in memory.</summary>
public sealed class FileRandomAccessData : IMediaRandomAccessData
{
    public FileRandomAccessData(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Path = System.IO.Path.GetFullPath(path);
        Length = new FileInfo(Path).Length;
    }

    private readonly object _leaseGate = new();
    private SafeFileHandle? _leasedHandle;
    private int _leaseCount;
    private byte[]? _readBuffer;
    private long _bufferOffset = -1;
    private int _bufferCount;

    internal IDisposable LeaseForOpticalSession()
    {
        lock (_leaseGate)
        {
            _leasedHandle ??= File.OpenHandle(Path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.RandomAccess);
            _leaseCount++;
            return new ReadLease(this);
        }
    }
    private sealed class ReadLease(FileRandomAccessData source) : IDisposable
    {
        private FileRandomAccessData? _source = source;
        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _source, null);
            if (owner is null) return;
            lock (owner._leaseGate)
            {
                if (--owner._leaseCount != 0) return;
                var handle = owner._leasedHandle;
                owner._leasedHandle = null;
                owner._readBuffer = null; owner._bufferOffset = -1; owner._bufferCount = 0;
                handle?.Dispose();
            }
        }
    }

    public string Path { get; }

    public long Length { get; }

    public ValueTask ReadExactlyAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        if (offset > Length || destination.Length > Length - offset)
            throw new ArgumentOutOfRangeException(nameof(destination), "The requested range exceeds the file data source.");
        cancellationToken.ThrowIfCancellationRequested();
        if (destination.IsEmpty) return ValueTask.CompletedTask;
        if (TryReadLeased(offset, destination, cancellationToken)) return ValueTask.CompletedTask;
        return ReadUnleasedAsync(offset, destination, cancellationToken);
    }

    internal bool TryReadLeased(long offset, Memory<byte> destination, CancellationToken cancellationToken)
    {
        lock (_leaseGate)
        {
            if (_leasedHandle is { } handle)
            {
                _readBuffer ??= new byte[64 * 1024];
                int completed = 0;
                while (completed < destination.Length)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    long position = offset + completed;
                    if (position < _bufferOffset || position >= _bufferOffset + _bufferCount)
                    {
                        _bufferOffset = position / _readBuffer.Length * _readBuffer.Length;
                        _bufferCount = (int)Math.Min(_readBuffer.Length, Length - _bufferOffset);
                        if (_bufferCount <= 0) throw new EndOfStreamException();
                        int read = 0;
                        while (read < _bufferCount)
                        {
                            int count = RandomAccess.Read(handle, _readBuffer.AsSpan(read, _bufferCount - read), _bufferOffset + read);
                            if (count == 0) throw new EndOfStreamException();
                            read += count;
                        }
                    }
                    int within = (int)(position - _bufferOffset);
                    int take = Math.Min(destination.Length - completed, _bufferCount - within);
                    _readBuffer.AsMemory(within, take).CopyTo(destination[completed..]); completed += take;
                }
                return true;
            }
        }
        return false;
    }

    private async ValueTask ReadUnleasedAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.Asynchronous | FileOptions.RandomAccess);
        stream.Seek(offset, SeekOrigin.Begin);

        var totalRead = 0;
        while (totalRead < destination.Length)
        {
            var read = await stream.ReadAsync(destination[totalRead..], cancellationToken).ConfigureAwait(false);
            if (read == 0)
                throw new EndOfStreamException($"The media source ended at byte {offset + totalRead}.");
            totalRead += read;
        }
    }
}
