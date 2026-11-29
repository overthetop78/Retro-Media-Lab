using System.Net;
using System.Net.Sockets;

namespace RetroMediaLab.Network.Configuration;

[Flags]
public enum NatTransportProtocol
{
    Tcp = 1,
    Udp = 2
}

public sealed record NatPortForward
{
    public NatPortForward(IPAddress guestAddress, ushort hostFirst, ushort hostLast,
        ushort guestFirst, ushort guestLast, NatTransportProtocol protocols)
    {
        ArgumentNullException.ThrowIfNull(guestAddress);
        if (guestAddress.AddressFamily != AddressFamily.InterNetwork || guestAddress.Equals(IPAddress.Any)
            || guestAddress.GetAddressBytes()[0] >= 224)
            throw new ArgumentException("A guest unicast IPv4 address is required.", nameof(guestAddress));
        if (hostFirst == 0 || hostLast < hostFirst || guestFirst == 0 || guestLast < guestFirst
            || hostLast - hostFirst != guestLast - guestFirst)
            throw new ArgumentException("Host and guest port ranges must be nonzero, ordered and the same size.");
        const NatTransportProtocol supported = NatTransportProtocol.Tcp | NatTransportProtocol.Udp;
        if (protocols == 0 || (protocols & ~supported) != 0)
            throw new ArgumentOutOfRangeException(nameof(protocols));

        GuestAddress = guestAddress;
        HostFirst = hostFirst;
        HostLast = hostLast;
        GuestFirst = guestFirst;
        GuestLast = guestLast;
        Protocols = protocols;
    }

    public IPAddress GuestAddress { get; }
    public ushort HostFirst { get; }
    public ushort HostLast { get; }
    public ushort GuestFirst { get; }
    public ushort GuestLast { get; }
    public NatTransportProtocol Protocols { get; }

    public bool ConflictsWith(NatPortForward other) =>
        (Protocols & other.Protocols) != 0 && HostFirst <= other.HostLast && other.HostFirst <= HostLast;
}
