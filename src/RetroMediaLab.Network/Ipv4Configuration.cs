using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace RetroMediaLab.Network;

public sealed record Ipv4Configuration
{
    private readonly uint _network;
    private readonly uint _broadcast;

    public Ipv4Configuration(IPAddress subnet, int prefixLength, IPAddress? gateway = null,
        IPAddress? dhcpFirst = null, IPAddress? dhcpLast = null, IPAddress? dnsServer = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(prefixLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(prefixLength, 30);
        uint mask = prefixLength == 0 ? 0 : uint.MaxValue << (32 - prefixLength);
        _network = ReadAddress(subnet) & mask;
        _broadcast = _network | ~mask;
        Network = WriteAddress(_network);
        Mask = WriteAddress(mask);
        PrefixLength = prefixLength;
        if (gateway is not null && !IsHostAddress(gateway))
            throw new ArgumentException("The gateway must be a host address on this subnet.", nameof(gateway));
        Gateway = gateway;

        if ((dhcpFirst is null) != (dhcpLast is null))
            throw new ArgumentException("A DHCP range requires both endpoints.");
        if (dhcpFirst is not null && dhcpLast is not null)
        {
            uint first = ReadAddress(dhcpFirst);
            uint last = ReadAddress(dhcpLast);
            if (!IsHostAddress(dhcpFirst) || !IsHostAddress(dhcpLast) || first > last)
                throw new ArgumentException("The DHCP range must be ordered and contained in the subnet.");
            if (gateway is not null && ReadAddress(gateway) >= first && ReadAddress(gateway) <= last)
                throw new ArgumentException("The DHCP range cannot include the gateway.");
        }
        DhcpFirst = dhcpFirst;
        DhcpLast = dhcpLast;
        if (dnsServer is not null && (dnsServer.AddressFamily != AddressFamily.InterNetwork
            || dnsServer.Equals(IPAddress.Any) || dnsServer.GetAddressBytes()[0] >= 224))
            throw new ArgumentException("A unicast IPv4 DNS server is required.", nameof(dnsServer));
        DnsServer = dnsServer;
    }

    public IPAddress Network { get; }
    public IPAddress Mask { get; }
    public int PrefixLength { get; }
    public IPAddress? Gateway { get; }
    public IPAddress? DhcpFirst { get; }
    public IPAddress? DhcpLast { get; }
    public IPAddress? DnsServer { get; }

    public bool IsHostAddress(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
            return false;
        uint value = ReadAddress(address);
        return value > _network && value < _broadcast;
    }

    internal static uint ReadAddress(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
            throw new ArgumentException("An IPv4 address is required.", nameof(address));
        Span<byte> bytes = stackalloc byte[4];
        address.TryWriteBytes(bytes, out _);
        return BinaryPrimitives.ReadUInt32BigEndian(bytes);
    }

    internal static IPAddress WriteAddress(uint address)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, address);
        return new IPAddress(bytes);
    }
}
