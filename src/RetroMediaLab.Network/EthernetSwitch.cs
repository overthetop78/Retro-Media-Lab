using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Threading.Channels;

namespace RetroMediaLab.Network;

public sealed class EthernetSwitch
{
    private const int AddressLength = 6;
    private const int MinimumFrameLength = 14;
    internal const int MaximumFrameLength = 1522;
    private const int ReceiveQueueLimit = 256;
    private readonly object _gate = new();
    private readonly Dictionary<PhysicalAddress, Port> _ports = [];
    private Port? _uplink;

    public static PhysicalAddress CreateMacAddress()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(AddressLength);
        bytes[0] = (byte)((bytes[0] & 0xfc) | 0x02);
        return new PhysicalAddress(bytes);
    }

    public Port Connect(PhysicalAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        byte[] bytes = address.GetAddressBytes();
        if (bytes.Length != AddressLength || (bytes[0] & 1) != 0 || bytes.All(value => value == 0))
            throw new ArgumentException("A nonzero unicast Ethernet address is required.", nameof(address));

        lock (_gate)
        {
            var port = new Port(this, address);
            if (!_ports.TryAdd(address, port))
                throw new InvalidOperationException("The Ethernet address is already connected.");
            return port;
        }
    }

    public Port ConnectUplink()
    {
        lock (_gate)
        {
            if (_uplink is not null)
                throw new InvalidOperationException("An Ethernet uplink is already connected.");
            return _uplink = new Port(this, null);
        }
    }

    private void Forward(Port source, ReadOnlySpan<byte> frame)
    {
        if (frame.Length is < MinimumFrameLength or > MaximumFrameLength)
            throw new ArgumentException("Invalid Ethernet frame length.", nameof(frame));

        var destination = new PhysicalAddress(frame[..AddressLength].ToArray());
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(source.Disconnected, source);
            if ((frame[0] & 1) == 0 && _ports.TryGetValue(destination, out var target))
            {
                if (target != source)
                    target.Enqueue(frame);
                return;
            }

            foreach (var port in _ports.Values)
                if (port != source)
                    port.Enqueue(frame);
            if (_uplink != source)
                _uplink?.Enqueue(frame);
        }
    }

    public sealed class Port : IDisposable
    {
        private readonly EthernetSwitch _owner;
        private readonly Channel<byte[]> _received = Channel.CreateBounded<byte[]>(ReceiveQueueLimit);

        internal Port(EthernetSwitch owner, PhysicalAddress? address)
        {
            _owner = owner;
            Address = address;
        }

        public PhysicalAddress? Address { get; }
        internal bool Disconnected { get; private set; }

        public void Send(ReadOnlySpan<byte> frame) => _owner.Forward(this, frame);

        public bool TryReceive(out ReadOnlyMemory<byte> frame)
        {
            lock (_owner._gate)
            {
                bool available = _received.Reader.TryRead(out byte[]? bytes);
                frame = bytes;
                return available;
            }
        }

        internal ValueTask<bool> WaitToReceiveAsync(CancellationToken cancellationToken) =>
            _received.Reader.WaitToReadAsync(cancellationToken);

        internal void Enqueue(ReadOnlySpan<byte> frame)
        {
            if (_received.Reader.Count < ReceiveQueueLimit)
                _received.Writer.TryWrite(frame.ToArray());
        }

        public void Dispose()
        {
            lock (_owner._gate)
            {
                if (Disconnected)
                    return;
                Disconnected = true;
                if (Address is { } address)
                    _owner._ports.Remove(address);
                else
                    _owner._uplink = null;
                _received.Writer.Complete();
                while (_received.Reader.TryRead(out _))
                {
                }
            }
        }
    }
}
