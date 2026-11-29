using System.Net.Sockets;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network.Tunnels;

internal sealed class EthernetDatagramTunnel(Socket socket) : IEthernetUplink
{
    private const int MinimumFrameLength = 14;
    private readonly byte[] _receiveBuffer = new byte[EthernetSwitch.MaximumFrameLength + 1];

    public async ValueTask<int> ReceiveAsync(Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        if (destination.Length < EthernetSwitch.MaximumFrameLength)
            throw new ArgumentException("The destination must fit a full Ethernet frame.", nameof(destination));

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int length;
            try
            {
                length = await socket.ReceiveAsync(_receiveBuffer.AsMemory(), SocketFlags.None, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SocketException error) when (error.SocketErrorCode is SocketError.MessageSize or SocketError.ConnectionReset or SocketError.ConnectionRefused)
            {
                continue;
            }
            if (length is < MinimumFrameLength or > EthernetSwitch.MaximumFrameLength)
                continue;
            _receiveBuffer.AsMemory(0, length).CopyTo(destination);
            return length;
        }
    }

    public async ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken cancellationToken = default)
    {
        if (frame.Length is < MinimumFrameLength or > EthernetSwitch.MaximumFrameLength)
            throw new ArgumentOutOfRangeException(nameof(frame));

        await socket.SendAsync(frame, SocketFlags.None, cancellationToken).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        socket.Dispose();
        return ValueTask.CompletedTask;
    }
}
