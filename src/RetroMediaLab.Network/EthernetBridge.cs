using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network;

public sealed class EthernetBridge : IAsyncDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly EthernetSwitch.Port _port;
    private readonly IEthernetUplink _uplink;
    private int _disposed;

    public EthernetBridge(EthernetSwitch ethernetSwitch, IEthernetUplink uplink)
    {
        ArgumentNullException.ThrowIfNull(ethernetSwitch);
        ArgumentNullException.ThrowIfNull(uplink);
        _uplink = uplink;
        _port = ethernetSwitch.ConnectUplink();
        Completion = RunAsync();
    }

    public Task Completion { get; }

    private async Task RunAsync()
    {
        CancellationToken token = _stop.Token;
        Task ingress = Task.Run(() => ReceiveAsync(token));
        Task egress = Task.Run(() => SendAsync(token));
        try
        {
            await Task.WhenAny(ingress, egress).ConfigureAwait(false);
            _stop.Cancel();
            await Task.WhenAll(ingress, egress).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            _port.Dispose();
        }
    }

    private async Task ReceiveAsync(CancellationToken token)
    {
        byte[] buffer = new byte[EthernetSwitch.MaximumFrameLength];
        while (!token.IsCancellationRequested)
        {
            int length = await _uplink.ReceiveAsync(buffer, token).ConfigureAwait(false);
            if (length == 0)
                return;
            _port.Send(buffer.AsSpan(0, length));
        }
    }

    private async Task SendAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && await _port.WaitToReceiveAsync(token).ConfigureAwait(false))
        {
            if (_port.TryReceive(out var frame))
                await _uplink.SendAsync(frame, token).ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            await Completion.ConfigureAwait(false);
            return;
        }

        try
        {
            _stop.Cancel();
            await Completion.ConfigureAwait(false);
        }
        finally
        {
            _stop.Dispose();
        }
    }
}
