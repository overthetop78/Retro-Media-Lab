namespace RetroMediaLab.Network.Interfaces;

public interface IEthernetUplink : IAsyncDisposable
{
    ValueTask<int> ReceiveAsync(Memory<byte> destination, CancellationToken cancellationToken = default);
    ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken cancellationToken = default);
}
