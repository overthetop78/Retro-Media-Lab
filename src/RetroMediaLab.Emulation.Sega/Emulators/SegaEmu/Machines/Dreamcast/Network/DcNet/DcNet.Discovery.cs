using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Network.DcNet;

internal sealed partial class DcNetService
{
    private async Task<(IPAddress, string)> FindAccessPointAsync(CancellationToken cancellation)
    {
        IPAddress address = (await Dns.GetHostAddressesAsync(DefaultHost, AddressFamily.InterNetwork, cancellation)
            .ConfigureAwait(false)).FirstOrDefault() ?? throw new SocketException((int)SocketError.HostNotFound);
        var mainEndpoint = new IPEndPoint(address, EthernetPort);
        var points = new List<AccessPoint>();
        using var socket = new UdpClient(AddressFamily.InterNetwork);
        if (localAddress is not null)
            socket.Client.Bind(new IPEndPoint(localAddress, 0));
        await socket.SendAsync(DiscoveryPacket(Discover), mainEndpoint, cancellation).ConfigureAwait(false);

        for (int attempt = 0; attempt < DiscoveryAttempts; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            timeout.CancelAfter(DiscoveryTimeoutMilliseconds);
            try
            {
                if (attempt != 0)
                {
                    foreach (AccessPoint point in points)
                        if (point.Count == 0)
                            await socket.SendAsync(DiscoveryPacket(Ping), point.Endpoint, timeout.Token).ConfigureAwait(false);
                }

                while (true)
                {
                    UdpReceiveResult packet = await socket.ReceiveAsync(timeout.Token).ConfigureAwait(false);
                    byte[] data = packet.Buffer;
                    if (points.Count == 0)
                    {
                        if (!packet.RemoteEndPoint.Equals(mainEndpoint) || data.Length < DiscoveryHeaderSize || data.Length > MaximumDiscoveryPacketSize
                            || BinaryPrimitives.ReadUInt32LittleEndian(data) != DiscoveryMagic || data[sizeof(uint)] != Discover)
                            continue;
                        for (int i = DiscoveryHeaderSize; i + DiscoveryHeaderSize <= data.Length;)
                        {
                            int nameLength = data[i + sizeof(uint)];
                            if (nameLength > data.Length - i - DiscoveryHeaderSize)
                                break;
                            points.Add(new AccessPoint(
                                new IPEndPoint(new IPAddress(data.AsSpan(i, sizeof(uint))), EthernetPort),
                                Encoding.UTF8.GetString(data, i + DiscoveryHeaderSize, nameLength)));
                            i += DiscoveryHeaderSize + nameLength;
                        }
                        if (points.Count <= 1)
                            return points.Count == 0 ? (address, "") : (points[0].Endpoint.Address, points[0].Name);

                        foreach (AccessPoint point in points)
                            await socket.SendAsync(DiscoveryPacket(Ping), point.Endpoint, timeout.Token).ConfigureAwait(false);
                        continue;
                    }

                    if (data.Length != DiscoveryTimedPacketSize
                        || BinaryPrimitives.ReadUInt32LittleEndian(data) != DiscoveryMagic
                        || data[sizeof(uint)] != Pong)
                        continue;
                    AccessPoint? reply = points.Find(point => point.Endpoint.Equals(packet.RemoteEndPoint));
                    if (reply is null)
                        continue;
                    reply.Ping += unchecked((int)(Environment.TickCount64 - BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(DiscoveryHeaderSize))));
                    if (++reply.Count >= DiscoveryReplyTarget)
                        return SelectAccessPoint(points);
                    await socket.SendAsync(DiscoveryPacket(Ping), reply.Endpoint, timeout.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { }
        }

        return points.Count == 0 ? (address, "") : SelectAccessPoint(points);
    }

    private static (IPAddress, string) SelectAccessPoint(List<AccessPoint> points)
    {
        AccessPoint? best = null;
        int bestPing = InitialBestPing;
        foreach (AccessPoint point in points)
        {
            if (point.Count == 0)
            {
                Debug.WriteLine(DreamcastNetworkDiagnostics.DiscoveryNoReply(point.Name, point.Endpoint.Address));
                continue;
            }
            int ping = point.Ping / point.Count;
            Debug.WriteLine(DreamcastNetworkDiagnostics.DiscoveryPing(point.Name, point.Endpoint.Address, ping, point.Count));
            if (ping < bestPing)
            {
                best = point;
                bestPing = ping;
            }
        }
        best ??= points[0];
        return (best.Endpoint.Address, best.Name);
    }

    private static byte[] DiscoveryPacket(byte type)
    {
        byte[] packet = new byte[type == Ping ? DiscoveryTimedPacketSize : DiscoveryHeaderSize];
        BinaryPrimitives.WriteUInt32LittleEndian(packet, DiscoveryMagic);
        packet[sizeof(uint)] = type;
        if (type == Ping)
            BinaryPrimitives.WriteInt64LittleEndian(packet.AsSpan(DiscoveryHeaderSize), Environment.TickCount64);
        return packet;
    }

    private sealed class AccessPoint(IPEndPoint endpoint, string name)
    {
        internal IPEndPoint Endpoint { get; } = endpoint;
        internal string Name { get; } = name;
        internal int Ping { get; set; }
        internal int Count { get; set; }
    }

}
