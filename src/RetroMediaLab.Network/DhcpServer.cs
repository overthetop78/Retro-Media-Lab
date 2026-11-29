using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;

namespace RetroMediaLab.Network;

public sealed class DhcpServer : IDisposable
{
    private const int EthernetLength = 14;
    private const int Ipv4Length = 20;
    private const int UdpLength = 8;
    private const int BootpLength = 240;
    private const int ClientPort = 68;
    private const int ServerPort = 67;
    private const uint Cookie = 0x63825363;
    private const int LeaseSeconds = 86400;
    private const int PollFrameLimit = 64;
    private readonly EthernetSwitch.Port _port;
    private readonly Ipv4Configuration _configuration;
    private readonly DhcpLeasePool _pool;
    private readonly IPAddress _serverAddress;
    private readonly byte[] _serverMac;
    private readonly bool _hasReservations;

    public DhcpServer(EthernetSwitch ethernetSwitch, Ipv4Configuration configuration, IPAddress serverAddress,
        PhysicalAddress mac, IReadOnlyDictionary<PhysicalAddress, IPAddress>? reservations = null)
    {
        if (!configuration.IsHostAddress(serverAddress))
            throw new ArgumentException("DHCP server address must be on the local subnet.", nameof(serverAddress));
        if (configuration.DhcpFirst is { } first && configuration.DhcpLast is { } last &&
            Ipv4Configuration.ReadAddress(serverAddress) >= Ipv4Configuration.ReadAddress(first) &&
            Ipv4Configuration.ReadAddress(serverAddress) <= Ipv4Configuration.ReadAddress(last))
            throw new ArgumentException("The DHCP pool includes the server address.", nameof(serverAddress));

        if (reservations?.Values.Contains(serverAddress) == true)
            throw new ArgumentException("A reservation uses the DHCP server address.", nameof(reservations));

        _pool = new DhcpLeasePool(configuration, reservations ?? new Dictionary<PhysicalAddress, IPAddress>());
        _hasReservations = reservations is { Count: > 0 };
        _configuration = configuration;
        _serverAddress = serverAddress;
        _serverMac = mac.GetAddressBytes();
        _port = ethernetSwitch.Connect(mac);
    }

    internal bool Matches(Ipv4Configuration configuration, IPAddress serverAddress) =>
        !_hasReservations && _configuration == configuration && _serverAddress.Equals(serverAddress);

    internal IPAddress ServerAddress => _serverAddress;
    internal Ipv4Configuration Configuration => _configuration;

    public void Poll()
    {
        for (int i = 0; i < PollFrameLimit && _port.TryReceive(out var frame); i++)
            Process(frame.Span);
    }

    private void Process(ReadOnlySpan<byte> frame)
    {
        if (frame.Length >= EthernetLength + 28 && BinaryPrimitives.ReadUInt16BigEndian(frame[12..]) == 0x0806)
        {
            ReplyToArp(_port, _serverMac, _serverAddress, frame);
            return;
        }
        if (frame.Length < EthernetLength + Ipv4Length + UdpLength + BootpLength ||
            BinaryPrimitives.ReadUInt16BigEndian(frame[12..]) != 0x0800)
            return;
        ReadOnlySpan<byte> ip = frame[EthernetLength..];
        int headerLength = (ip[0] & 0x0f) * 4;
        int totalLength = BinaryPrimitives.ReadUInt16BigEndian(ip[2..]);
        if (ip[0] >> 4 != 4 || headerLength < Ipv4Length || totalLength > ip.Length ||
            totalLength < headerLength + UdpLength + BootpLength || ip[9] != 17 ||
            (BinaryPrimitives.ReadUInt16BigEndian(ip[6..]) & 0x3fff) != 0)
            return;

        ReadOnlySpan<byte> udp = ip[headerLength..totalLength];
        int udpLength = BinaryPrimitives.ReadUInt16BigEndian(udp[4..]);
        if (udpLength < UdpLength + BootpLength || udpLength > udp.Length ||
            BinaryPrimitives.ReadUInt16BigEndian(udp) != ClientPort ||
            BinaryPrimitives.ReadUInt16BigEndian(udp[2..]) != ServerPort)
            return;

        ReadOnlySpan<byte> request = udp[UdpLength..udpLength];
        ReadOnlySpan<byte> macBytes = request.Slice(28, 6);
        if (request[0] != 1 || request[1] != 1 || request[2] != 6 ||
            BinaryPrimitives.ReadUInt32BigEndian(request[24..]) != 0 || !macBytes.SequenceEqual(frame.Slice(6, 6)) ||
            BinaryPrimitives.ReadUInt32BigEndian(request[236..]) != Cookie)
            return;
        if (!ReadOptions(request[BootpLength..], out byte type, out IPAddress? requested, out IPAddress? server) ||
            server is not null && !server.Equals(_serverAddress))
            return;

        var mac = new PhysicalAddress(macBytes.ToArray());
        uint current = BinaryPrimitives.ReadUInt32BigEndian(request[12..]);
        IPAddress? assigned;
        switch (type)
        {
            case 1:
                assigned = _pool.FindOrLease(mac, TimeSpan.FromMinutes(1), requested)
                    ?? _pool.FindOrLease(mac, TimeSpan.FromMinutes(1));
                if (assigned is not null)
                    Reply(request, 2, assigned);
                break;
            case 3:
                requested ??= current == 0 ? null : Ipv4Configuration.WriteAddress(current);
                if (requested is not null)
                {
                    assigned = _pool.FindOrLease(mac, TimeSpan.FromSeconds(LeaseSeconds), requested);
                    Reply(request, assigned is null ? (byte)6 : (byte)5, assigned);
                }
                break;
            case 7 when current != 0:
                _pool.Release(mac, Ipv4Configuration.WriteAddress(current));
                break;
        }
    }

    private static void ReplyToArp(EthernetSwitch.Port port, ReadOnlySpan<byte> serverMac, IPAddress serverAddress, ReadOnlySpan<byte> frame)
    {
        ReadOnlySpan<byte> arp = frame[EthernetLength..];
        ReadOnlySpan<byte> requestHeader = [0, 1, 8, 0, 6, 4, 0, 1];
        if (!arp[..8].SequenceEqual(requestHeader) ||
            !arp.Slice(8, 6).SequenceEqual(frame.Slice(6, 6)) ||
            BinaryPrimitives.ReadUInt32BigEndian(arp[24..]) != Ipv4Configuration.ReadAddress(serverAddress))
            return;

        Span<byte> reply = stackalloc byte[60];
        reply.Clear();
        frame.Slice(6, 6).CopyTo(reply);
        serverMac.CopyTo(reply[6..]);
        frame.Slice(12, 10).CopyTo(reply[12..]);
        reply[21] = 2;
        Span<byte> payload = reply[EthernetLength..];
        serverMac.CopyTo(payload[8..]);
        arp.Slice(24, 4).CopyTo(payload[14..]);
        arp.Slice(8, 10).CopyTo(payload[18..]);
        port.Send(reply);
    }

    private static bool ReadOptions(ReadOnlySpan<byte> options, out byte type, out IPAddress? requested, out IPAddress? server)
    {
        type = 0;
        requested = server = null;
        while (!options.IsEmpty)
        {
            byte option = options[0];
            options = options[1..];
            if (option == 255) return type != 0;
            if (option == 0) continue;
            if (options.IsEmpty || options.Length - 1 < options[0]) return false;
            int length = options[0];
            var value = options.Slice(1, length);
            if (option == 53 && length == 1) type = value[0];
            if (option == 50 && length == 4) requested = new IPAddress(value);
            if (option == 54 && length == 4) server = new IPAddress(value);
            options = options[(length + 1)..];
        }
        return false;
    }

    private void Reply(ReadOnlySpan<byte> request, byte type, IPAddress? assigned)
    {
        const int ReplyLength = 300;
        Span<byte> frame = stackalloc byte[EthernetLength + Ipv4Length + UdpLength + ReplyLength];
        frame.Clear();
        bool broadcast = assigned is null || (request[10] & 0x80) != 0;
        if (broadcast) frame[..6].Fill(255);
        else request.Slice(28, 6).CopyTo(frame);
        _serverMac.CopyTo(frame[6..]);
        BinaryPrimitives.WriteUInt16BigEndian(frame[12..], 0x0800);

        Span<byte> ip = frame[EthernetLength..];
        ip[0] = 0x45;
        BinaryPrimitives.WriteUInt16BigEndian(ip[2..], (ushort)ip.Length);
        ip[8] = 64;
        ip[9] = 17;
        _serverAddress.TryWriteBytes(ip[12..16], out _);
        if (broadcast) ip[16..20].Fill(255);
        else assigned!.TryWriteBytes(ip[16..20], out _);
        uint sum = 0;
        for (int offset = 0; offset < Ipv4Length; offset += 2)
            sum += BinaryPrimitives.ReadUInt16BigEndian(ip[offset..]);
        while (sum > ushort.MaxValue) sum = (sum & ushort.MaxValue) + (sum >> 16);
        BinaryPrimitives.WriteUInt16BigEndian(ip[10..], (ushort)~sum);

        Span<byte> udp = ip[Ipv4Length..];
        BinaryPrimitives.WriteUInt16BigEndian(udp, ServerPort);
        BinaryPrimitives.WriteUInt16BigEndian(udp[2..], ClientPort);
        BinaryPrimitives.WriteUInt16BigEndian(udp[4..], (ushort)udp.Length);

        Span<byte> reply = udp[UdpLength..];
        request[..BootpLength].CopyTo(reply);
        reply[0] = 2;
        reply[3] = 0;
        reply[12..28].Clear();
        reply[44..236].Clear();
        assigned?.TryWriteBytes(reply[16..20], out _);
        int cursor = BootpLength;
        reply[cursor++] = 53;
        reply[cursor++] = 1;
        reply[cursor++] = type;
        WriteOption(reply, ref cursor, 54, _serverAddress);
        if (assigned is not null)
        {
            reply[cursor++] = 51;
            reply[cursor++] = 4;
            BinaryPrimitives.WriteUInt32BigEndian(reply[cursor..], LeaseSeconds);
            cursor += 4;
            WriteOption(reply, ref cursor, 1, _configuration.Mask);
            if (_configuration.Gateway is { } gateway)
                WriteOption(reply, ref cursor, 3, gateway);
            if (_configuration.DnsServer is { } dns)
                WriteOption(reply, ref cursor, 6, dns);
        }
        reply[cursor] = 255;
        _port.Send(frame);
    }

    private static void WriteOption(Span<byte> reply, ref int cursor, byte option, IPAddress address)
    {
        reply[cursor++] = option;
        reply[cursor++] = 4;
        address.TryWriteBytes(reply[cursor..], out _);
        cursor += 4;
    }

    public void Dispose() => _port.Dispose();
}
