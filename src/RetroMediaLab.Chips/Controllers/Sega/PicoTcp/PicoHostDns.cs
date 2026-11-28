using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static class PicoHostDns
{
    private const int HeaderLength = 12;
    private const int QuestionSuffixLength = 4;
    private const int RecordSuffixLength = 10;
    private const int MaximumNameLength = 128;
    private const ushort AddressType = 1;
    private const ushort InternetClass = 1;
    private const int DnsPort = 53;
    private const int GetInterfaceList = 0x4004747f;
    private const int InterfaceInfoSize = 76;
    private const int MaximumInterfaces = 20;
    private const uint InterfaceUp = 1;
    private static readonly List<uint> LocalAddresses = [];
    private static int _nextId = unchecked((int)Environment.TickCount64);

    internal sealed class NonblockingResolver : IDisposable
    {
        private Socket? _socket;

        internal void GetHostByName(string host, PicoIp4 dns)
        {
            Trace.WriteLine($"get_host_by_name: {host}");
            _socket ??= new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            _socket.Blocking = false;
            var destination = new IPEndPoint(new IPAddress(dns.Address), DnsPort);
            Span<byte> buffer = stackalloc byte[1024];
            int length = MakeQuery(buffer, host);
            try
            {
                _socket.SendTo(buffer[..length], SocketFlags.None, destination);
            }
            catch (SocketException error)
            {
                Trace.TraceWarning($"DNS sendto failed: {error.Message}");
            }
        }

        internal int GetDnsAnswer(ref PicoIp4 address, PicoIp4 dns)
        {
            Span<byte> buffer = stackalloc byte[1024];
            EndPoint peer = new IPEndPoint(IPAddress.Any, 0);
            int length;
            try
            {
                if (_socket is null)
                    return -1;
                length = _socket.ReceiveFrom(buffer, SocketFlags.None, ref peer);
            }
            catch (SocketException error)
            {
                if (error.SocketErrorCode is not (SocketError.WouldBlock or SocketError.TryAgain))
                    Trace.TraceWarning($"DNS recvfrom failed: {error.Message}");
                return -1;
            }

            if (!((IPEndPoint)peer).Address.Equals(new IPAddress(dns.Address)))
                return -1;

            PicoIp4 answer = ParseResponse(buffer[..length]);
            if (answer.Address == uint.MaxValue)
                return -1;
            address = answer;
            return 0;
        }

        public void Dispose()
        {
            Socket? socket = _socket;
            try
            {
                socket?.Dispose();
            }
            finally
            {
                _socket = null;
            }
        }
    }

    internal static bool IsLocalAddress(uint address)
    {
        if (LocalAddresses.Count == 0)
        {
            Socket socket;
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            }
            catch (SocketException)
            {
                Trace.TraceWarning("WSASocket failed");
                return false;
            }

            try
            {
                byte[] interfaces = new byte[MaximumInterfaces * InterfaceInfoSize];
                int size = socket.IOControl(GetInterfaceList, null, interfaces);
                int count = size / InterfaceInfoSize;
                for (int index = 0; index < count; index++)
                {
                    ReadOnlySpan<byte> entry = interfaces.AsSpan(index * InterfaceInfoSize, InterfaceInfoSize);
                    if ((BinaryPrimitives.ReadUInt32LittleEndian(entry) & InterfaceUp) == 0)
                        continue;
                    if (BinaryPrimitives.ReadUInt16LittleEndian(entry[4..]) != (ushort)AddressFamily.InterNetwork)
                        continue;
                    LocalAddresses.Add(BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]));
                }
            }
            catch (SocketException)
            {
                Trace.TraceWarning("WSAIoctl failed");
                return false;
            }
            finally
            {
                socket.Dispose();
            }
        }

        return LocalAddresses.Contains(address);
    }

    internal static int MakeQuery(Span<byte> buffer, string host)
    {
        buffer[..HeaderLength].Clear();
        ushort id = unchecked((ushort)(Interlocked.Increment(ref _nextId) - 1));
        BinaryPrimitives.WriteUInt16LittleEndian(buffer, id);
        buffer[2] = 1;
        BinaryPrimitives.WriteUInt16BigEndian(buffer[4..], 1);

        Span<byte> name = buffer[HeaderLength..];
        int textLength = Encoding.ASCII.GetBytes(host, name[1..]);
        name[textLength + 1] = 0;
        int label = 0;
        int cursor = 1;
        while (name[cursor] != 0)
        {
            if (name[cursor] == (byte)'.')
            {
                name[label] = unchecked((byte)(cursor - label - 1));
                label = cursor;
            }
            if (cursor > MaximumNameLength)
                break;
            cursor++;
        }
        name[label] = unchecked((byte)(cursor - label - 1));
        int nameLength = name.IndexOf((byte)0) + 1;
        Span<byte> question = name[nameLength..];
        BinaryPrimitives.WriteUInt16BigEndian(question, AddressType);
        BinaryPrimitives.WriteUInt16BigEndian(question[2..], InternetClass);
        return HeaderLength + nameLength + QuestionSuffixLength;
    }

    private static int DnsNameLength(ReadOnlySpan<byte> name)
    {
        if (name.IsEmpty)
            return -1;
        if ((name[0] & 0xc0) != 0)
            return 2;
        int end = name.IndexOf((byte)0);
        return end < 0 ? -1 : end + 1;
    }

    internal static PicoIp4 ParseResponse(ReadOnlySpan<byte> packet)
    {
        PicoIp4 invalid = new() { Address = uint.MaxValue };
        if (packet.Length < HeaderLength)
            return invalid;
        int questionEnd = packet[HeaderLength..].IndexOf((byte)0);
        if (questionEnd < 0)
            return invalid;

        int cursor = HeaderLength + questionEnd + 1 + QuestionSuffixLength;
        int answers = BinaryPrimitives.ReadUInt16BigEndian(packet[6..]);
        for (int index = 0; index < answers; index++)
        {
            if (cursor >= packet.Length)
                return invalid;
            int nameLength = DnsNameLength(packet[cursor..]);
            if (nameLength < 0 || packet.Length - cursor - nameLength < RecordSuffixLength)
                return invalid;

            cursor += nameLength;
            int type = BinaryPrimitives.ReadUInt16BigEndian(packet[cursor..]);
            int dataLength = BinaryPrimitives.ReadUInt16BigEndian(packet[(cursor + 8)..]);
            cursor += RecordSuffixLength;
            if (type == AddressType && packet.Length - cursor >= 4)
                return new PicoIp4 { Address = BinaryPrimitives.ReadUInt32LittleEndian(packet[cursor..]) };
            cursor += dataLength;
        }
        return invalid;
    }
}
