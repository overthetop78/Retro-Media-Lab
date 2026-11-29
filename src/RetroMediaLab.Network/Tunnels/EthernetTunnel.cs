using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network.Tunnels;

/// <summary>Frames Ethernet traffic over a caller-owned, connected duplex stream.</summary>
/// <remarks>Supports one concurrent receive and one concurrent send.</remarks>
public sealed class EthernetTunnel : IEthernetUplink
{
    private const int MinimumFrameLength = 14;
    private readonly Stream _stream;
    private readonly byte[] _receiveHeader = new byte[sizeof(ushort)];
    private readonly byte[] _sendBuffer = new byte[sizeof(ushort) + EthernetSwitch.MaximumFrameLength];
    private int _disposed;

    public EthernetTunnel(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanWrite)
            throw new ArgumentException("The tunnel requires a readable and writable stream.", nameof(stream));

        _stream = stream;
    }

    public async ValueTask<int> ReceiveAsync(Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (destination.Length < EthernetSwitch.MaximumFrameLength)
            throw new ArgumentException("The destination must fit a full Ethernet frame.", nameof(destination));

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            int headerLength = await _stream.ReadAsync(_receiveHeader, cancellationToken).ConfigureAwait(false);
            if (headerLength == 0)
                return 0;
            if (headerLength < _receiveHeader.Length)
                await _stream.ReadExactlyAsync(_receiveHeader.AsMemory(headerLength), cancellationToken).ConfigureAwait(false);

            int length = BinaryPrimitives.ReadUInt16BigEndian(_receiveHeader);
            if (length is < MinimumFrameLength or > EthernetSwitch.MaximumFrameLength)
                throw new InvalidDataException("Invalid Ethernet frame length in tunnel.");

            await _stream.ReadExactlyAsync(destination[..length], cancellationToken).ConfigureAwait(false);
            return length;
        }
        catch
        {
            Interlocked.Exchange(ref _disposed, 1);
            throw;
        }
    }

    public async ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (frame.Length is < MinimumFrameLength or > EthernetSwitch.MaximumFrameLength)
            throw new ArgumentOutOfRangeException(nameof(frame));

        BinaryPrimitives.WriteUInt16BigEndian(_sendBuffer, (ushort)frame.Length);
        frame.CopyTo(_sendBuffer.AsMemory(sizeof(ushort)));
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await _stream.WriteAsync(_sendBuffer.AsMemory(0, sizeof(ushort) + frame.Length), cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            Interlocked.Exchange(ref _disposed, 1);
            throw;
        }
    }

    public ValueTask DisposeAsync()
    {
        Interlocked.Exchange(ref _disposed, 1);
        return ValueTask.CompletedTask;
    }
}
