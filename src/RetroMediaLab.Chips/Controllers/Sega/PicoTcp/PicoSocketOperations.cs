using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoAddressing;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoIcmp4Constants;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_TCP || PICO_SUPPORT_UDP
#if PICO_SUPPORT_IPV6
internal unsafe interface IPicoSocketIpv6Routing
{
    PicoProtocol Protocol { get; }
    bool FindLink(PicoIp6* address);
    PicoDevice? FindLinkDevice(PicoIp6* address);
    PicoIp6* FindLinkLocal(void* device);
    PicoIp6* FindSource(PicoIp6* destination);
    PicoDevice? FindSourceDevice(PicoIp6* destination);
}
#endif

internal sealed unsafe partial class PicoSocketOperations(
    Action<PicoError> setError, IPicoIpv4Protocol? ipv4Routing,
    IPicoSocketUdpProtocol udp, PicoSocketTcp tcp, PicoStack stack
#if PICO_SUPPORT_IPV6
    , IPicoSocketIpv6Routing? ipv6Routing
#endif
#if PICO_SUPPORT_TCP
    , IPicoTcpProtocol tcpProtocol
#endif
#if PICO_SUPPORT_MCAST
    , Action<PicoSocket> deleteMulticast
#endif
    ) : IPicoSocketOperations
{
    private const int SocketLoopMinimum = 1;
    private const uint MinimumMss = 1280;
    private PicoProtocol? ipv4 => ipv4Routing?.Protocol;
#if PICO_SUPPORT_IPV6
    private PicoProtocol? ipv6 => ipv6Routing?.Protocol;
#endif
    private static PicoError _treeError;
    private static readonly PicoTree UdpTable = new(ComparePort, SetTreeError);
    private static readonly PicoTree TcpTable = new(ComparePort, SetTreeError);
    private static PicoSocketPort? _nextUdpPort;
    private static PicoSocketPort? _nextTcpPort;
    private static PicoTreeNode? _nextUdpIndex;
    private static PicoTreeNode? _nextTcpIndex;
    private readonly Dictionary<uint, PicoSocket> _pendingCollection = new();
#if PICO_SUPPORT_MUTEX
    private static readonly object Mutex = new();
#endif

    private static void SetTreeError(int error) => _treeError = (PicoError)error;

    private static int CompareFamily(PicoSocket a, PicoSocket b)
    {
#if PICO_SUPPORT_IPV6
        int firstIsIpv6 = a.Network?.Number == ProtocolIpv6 ? 1 : 0;
        int secondIsIpv6 = b.Network?.Number == ProtocolIpv6 ? 1 : 0;
        if (firstIsIpv6 < secondIsIpv6)
            return -1;
        if (firstIsIpv6 > secondIsIpv6)
            return 1;
#endif
        return 0;
    }

    private static int CompareIpv6(PicoSocket a, PicoSocket b)
    {
#if PICO_SUPPORT_IPV6
        if (a.Network?.Number != ProtocolIpv6 || b.Network?.Number != ProtocolIpv6)
            return 0;
        PicoIp6 first = a.LocalAddress.Ipv6;
        PicoIp6 second = b.LocalAddress.Ipv6;
        ReadOnlySpan<byte> left = new(first.Address, PicoConstants.Ipv6Size);
        ReadOnlySpan<byte> right = new(second.Address, PicoConstants.Ipv6Size);
        if (left.IndexOfAnyExcept((byte)0) < 0 || right.IndexOfAnyExcept((byte)0) < 0)
            return 0;

        return left.SequenceCompareTo(right);
#else
        return 0;
#endif
    }

    private static int CompareIpv4(PicoSocket a, PicoSocket b)
    {
#if PICO_SUPPORT_IPV4
        if (a.Network?.Number != ProtocolIpv4 || b.Network?.Number != ProtocolIpv4)
            return 0;
        if (a.LocalAddress.Ipv4.Address == PicoConstants.Ipv4Any || b.LocalAddress.Ipv4.Address == PicoConstants.Ipv4Any)
            return 0;
        return unchecked((int)(a.LocalAddress.Ipv4.Address - b.LocalAddress.Ipv4.Address));
#else
        return 0;
#endif
    }

    private static int CompareRemoteHost(PicoSocket a, PicoSocket b)
    {
#if PICO_SUPPORT_IPV6
        if (a.Network?.Number == ProtocolIpv6)
        {
            PicoIp6 first = a.RemoteAddress.Ipv6;
            PicoIp6 second = b.RemoteAddress.Ipv6;
            return new ReadOnlySpan<byte>(first.Address, PicoConstants.Ipv6Size)
                .SequenceCompareTo(new ReadOnlySpan<byte>(second.Address, PicoConstants.Ipv6Size));
        }
#endif
        return unchecked((int)(a.RemoteAddress.Ipv4.Address - b.RemoteAddress.Ipv4.Address));
    }

    private static int CompareAddresses(PicoSocket a, PicoSocket b)
    {
        int result = CompareIpv6(a, b);
        if (result == 0)
            result = CompareIpv4(a, b);
        if (result == 0)
            result = CompareRemoteHost(a, b);
        return result;
    }

    private static int CompareSocket(object left, object right)
    {
        var a = (PicoSocket)left;
        var b = (PicoSocket)right;
        int result = CompareFamily(a, b);
        if (result == 0)
            result = CompareAddresses(a, b);
        if (result == 0)
            result = b.RemotePort - a.RemotePort;
        return result;
    }

    private static int ComparePort(object left, object right)
    {
        var a = (PicoSocketPort)left;
        var b = (PicoSocketPort)right;
        if (a.Number < b.Number)
            return -1;
        if (a.Number > b.Number)
            return 1;
        return 0;
    }

    internal static PicoSocketPort? GetPort(ushort protocol, ushort port)
    {
        PicoSocketPort test = new(null!, port, 0);
        if (protocol == ProtocolUdp)
            return (PicoSocketPort?)UdpTable.FindKey(test);
        if (protocol == ProtocolTcp)
            return (PicoSocketPort?)TcpTable.FindKey(test);
        return null;
    }

#if PICO_SUPPORT_IPV4
    private static int IsPortInUseWithIpv4Address(PicoSocketPort? port, PicoIp4 ip)
    {
        if (port is not null)
        {
            foreach (PicoTreeNode node in port.Sockets.Traverse())
            {
                var socket = (PicoSocket)node.Key!;
                if (socket.Network?.Number == ProtocolIpv4)
                {
                    uint address = socket.LocalAddress.Ipv4.Address;
                    if (address == PicoConstants.Ipv4Any || address == ip.Address)
                        return 1;
                }
            }
        }
        return 0;
    }

    private static int IsIpv4PortInUse(PicoSocketPort? port, void* address)
    {
        PicoIp4 ip = address == null ? default : *(PicoIp4*)address;
        if (ip.Address == PicoConstants.Ipv4Any)
        {
            if (port is null)
                return 0;
            Debug.WriteLine("In use, and asked for ANY");
            return 1;
        }
        return IsPortInUseWithIpv4Address(port, ip);
    }
#endif

#if PICO_SUPPORT_IPV6
    private static int IsPortInUseWithIpv6Address(PicoSocketPort? port, PicoIp6 ip)
    {
        if (port is not null)
        {
            foreach (PicoTreeNode node in port.Sockets.Traverse())
            {
                var socket = (PicoSocket)node.Key!;
                if (socket.Network?.Number == ProtocolIpv6)
                {
                    PicoIp6 address = socket.LocalAddress.Ipv6;
                    ReadOnlySpan<byte> local = new(address.Address, PicoConstants.Ipv6Size);
                    if (local.IndexOfAnyExcept((byte)0) < 0 ||
                        local.SequenceEqual(new ReadOnlySpan<byte>(ip.Address, PicoConstants.Ipv6Size)))
                        return 1;
                }
            }
        }
        return 0;
    }

    private static int IsIpv6PortInUse(PicoSocketPort? port, void* address)
    {
        PicoIp6 ip = address == null ? default : *(PicoIp6*)address;
        if (new ReadOnlySpan<byte>(ip.Address, PicoConstants.Ipv6Size).IndexOfAnyExcept((byte)0) < 0)
        {
            if (port is null)
                return 0;
            Debug.WriteLine("In use, and asked for ANY");
            return 1;
        }
        return IsPortInUseWithIpv6Address(port, ip);
    }
#endif

    private static int IsGenericPortInUse(PicoSocketPort? port, void* address, PicoProtocol? network)
    {
#if PICO_SUPPORT_IPV4
        if (network?.Number == ProtocolIpv4 && IsIpv4PortInUse(port, address) != 0)
            return 1;
#endif
#if PICO_SUPPORT_IPV6
        if (network?.Number == ProtocolIpv6 && IsIpv6PortInUse(port, address) != 0)
            return 1;
#endif
        return 0;
    }

    internal static int IsPortFree(ushort protocol, ushort port, void* address, PicoProtocol? network)
    {
        PicoSocketPort? entry = GetPort(protocol, port);
        if (IsGenericPortInUse(entry, address, network) != 0)
            return 0;
        return 1;
    }

    private static int CheckSocket(PicoSocket socket)
    {
        PicoSocketPort? port = GetPort(socket.Protocol!.Number, socket.LocalPort);
        if (port is null)
            return -1;
        foreach (PicoTreeNode node in port.Sockets.Traverse())
        {
            if (ReferenceEquals(socket, node.Key))
                return 0;
        }
        return -1;
    }

    internal static PicoSocket? Find(ushort local, ushort remote)
    {
        PicoSocketPort? port = GetPort(ProtocolTcp, local);
        if (port is not null)
        {
            foreach (PicoTreeNode node in port.Sockets.Traverse())
            {
                var socket = (PicoSocket)node.Key!;
                if (socket.RemotePort == remote)
                    return socket;
            }
        }
        return null;
    }

    public sbyte Add(PicoSocket socket)
    {
        ushort protocol = socket.Protocol!.Number;
        if (protocol != ProtocolUdp && protocol != ProtocolTcp)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        PicoSocketPort? port = GetPort(protocol, socket.LocalPort);
#if PICO_SUPPORT_MUTEX
        lock (Mutex)
#endif
        {
            if (port is null)
            {
                try
                {
                    port = new PicoSocketPort(new PicoTree(CompareSocket, SetTreeError), socket.LocalPort, protocol);
                }
                catch (OutOfMemoryException)
                {
                    setError(PicoError.OutOfMemory);
                    return -1;
                }

                PicoTree table = protocol == ProtocolUdp ? UdpTable : TcpTable;
                if (table.Insert(port) is not null)
                {
                    setError(_treeError);
                    return -1;
                }
            }

            if (port.Sockets.Insert(socket) is not null)
            {
                setError(_treeError);
                return -1;
            }
            socket.State |= PicoSocketConstants.StateBound;
        }
#if DEBUG_SOCKET_TREE
        foreach (PicoTreeNode node in port.Sockets.Traverse())
        {
            var registered = (PicoSocket)node.Key!;
            ushort local = BitConverter.IsLittleEndian ? System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(registered.LocalPort) : registered.LocalPort;
            ushort remote = BitConverter.IsLittleEndian ? System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(registered.RemotePort) : registered.RemotePort;
            Debug.WriteLine($">>>> List Socket lc={local} rm={remote}");
        }
#endif
        return 0;
    }

    private void CleanQueues(PicoSocket socket)
    {
        PicoFrame* input = socket.Input.Dequeue();
        PicoFrame* output = socket.Output.Dequeue();
        while (input != null || output != null)
        {
            if (input != null)
            {
                PicoFrameOperations.Discard(input);
                input = socket.Input.Dequeue();
            }
            if (output != null)
            {
                PicoFrameOperations.Discard(output);
                output = socket.Output.Dequeue();
            }
        }

        socket.Input.Deinitialize();
        socket.Output.Deinitialize();
        tcp.Cleanup(socket);
    }

    private void CollectSocket(PicoSocket socket)
    {
        try
        {
            socket.Wakeup?.Invoke(PicoSocketConstants.EventDelete, socket);
        }
        finally
        {
            try
            {
                CleanQueues(socket);
            }
            finally
            {
                if (socket.Handle.IsAllocated)
                    socket.Handle.Free();
            }
        }
    }

    private void CollectPendingSocket(ulong timestamp, nint timer)
    {
        if (_pendingCollection.Remove((uint)timer, out PicoSocket? socket))
            CollectSocket(socket);
    }

    private static void CheckEmptySocketPort(PicoSocket socket, PicoSocketPort port)
    {
        if (port.Sockets.Empty())
        {
            if (socket.Protocol!.Number == ProtocolUdp)
                UdpTable.Delete(port);
            else if (socket.Protocol.Number == ProtocolTcp)
                TcpTable.Delete(port);
            if (ReferenceEquals(_nextTcpPort, port))
                _nextTcpPort = null;
            if (ReferenceEquals(_nextUdpPort, port))
                _nextUdpPort = null;
        }
    }

    private sbyte DeleteSocket(PicoSocket socket, bool immediate)
    {
        PicoSocketPort? port = GetPort(socket.Protocol!.Number, socket.LocalPort);
        if (port is null)
        {
            setError(PicoError.NoDeviceOrAddress);
            return -1;
        }

#if PICO_SUPPORT_MUTEX
        lock (Mutex)
#endif
        {
            port.Sockets.Delete(socket);
            CheckEmptySocketPort(socket, port);
#if PICO_SUPPORT_MCAST
            deleteMulticast(socket);
#endif
            PicoSocketTcp.Delete(socket);
            socket.State = PicoSocketConstants.StateClosed;
            if (immediate)
            {
                CollectSocket(socket);
                return 0;
            }

            uint timer = 0;
            try
            {
                _pendingCollection.EnsureCapacity(_pendingCollection.Count + 1);
                timer = stack.AddTimer(10, (timestamp, _) => CollectPendingSocket(timestamp, (nint)timer), 0);
            }
            catch (OutOfMemoryException)
            {
                setError(PicoError.OutOfMemory);
            }
            if (timer != 0)
            {
                _pendingCollection.Add(timer, socket);
                return 0;
            }

            Debug.WriteLine("SOCKET: Failed to start garbage collect timer, doing garbage collection now");
        }

        CollectSocket(socket);
        return -1;
    }

    public sbyte Delete(PicoSocket socket) => DeleteSocket(socket, immediate: false);

    public sbyte DeleteImmediate(PicoSocket socket) => DeleteSocket(socket, immediate: true);

    private static void UpdateTcpState(PicoSocket socket, ushort state)
    {
        if (state != 0)
        {
            socket.State &= 0x00ff;
            socket.State |= state;
        }
    }

    private sbyte AlterState(PicoSocket socket, ushort moreStates, ushort lessStates, ushort tcpState)
    {
        if ((moreStates & PicoSocketConstants.StateBound) != 0)
            return Add(socket);
        if ((lessStates & PicoSocketConstants.StateBound) != 0)
            return Delete(socket);
        if (GetPort(socket.Protocol!.Number, socket.LocalPort) is null)
        {
            setError(PicoError.NoDeviceOrAddress);
            return -1;
        }

        socket.State |= moreStates;
        socket.State = (ushort)(socket.State & ~lessStates);
        UpdateTcpState(socket, tcpState);
        return 0;
    }

    public int SetFamily(PicoSocket socket, ushort family)
    {
#if PICO_SUPPORT_IPV4
        if (family == ProtocolIpv4)
            socket.Network = ipv4;
#endif
#if PICO_SUPPORT_IPV6
        if (family == ProtocolIpv6)
            socket.Network = ipv6;
#endif
        return socket.Network is null ? -1 : 0;
    }

    private PicoSocket? OpenTransport(ushort protocol, ushort family)
    {
#if PICO_SUPPORT_UDP
        if (protocol == ProtocolUdp)
            return udp.Open();
#endif
#if PICO_SUPPORT_TCP
        if (protocol == ProtocolTcp)
            return tcp.Open(family);
#endif
        return null;
    }

    public PicoSocket? Open(ushort network, ushort protocol, PicoSocketWakeup? wakeup)
    {
        PicoSocket? socket = OpenTransport(protocol, network);
        if (socket is null)
        {
            setError(PicoError.ProtocolNotSupported);
            return null;
        }

        if (SetFamily(socket, network) != 0)
        {
            setError(PicoError.NetworkUnreachable);
            return null;
        }

        socket.Input.MaxSize = PicoSocketConstants.DefaultQueue;
        socket.Output.MaxSize = PicoSocketConstants.DefaultQueue;
        socket.Wakeup = wakeup;
        return socket;
    }

    private void CloneAddress(PicoSocket socket, PicoSocket original)
    {
#if PICO_SUPPORT_IPV4
        if (original.Network == ipv4)
        {
            socket.Network = ipv4;
            socket.LocalAddress.Ipv4 = original.LocalAddress.Ipv4;
            socket.RemoteAddress.Ipv4 = original.RemoteAddress.Ipv4;
        }
#endif
#if PICO_SUPPORT_IPV6
        if (original.Network == ipv6)
        {
            socket.Network = ipv6;
            socket.LocalAddress.Ipv6 = original.LocalAddress.Ipv6;
            socket.RemoteAddress.Ipv6 = original.RemoteAddress.Ipv6;
        }
#endif
    }

    public PicoSocket? Clone(PicoSocket original)
    {
        PicoSocket? socket = OpenTransport(original.Protocol!.Number, original.Network!.Number);
        if (socket is null)
        {
            setError(PicoError.ProtocolNotSupported);
            return null;
        }

        socket.LocalPort = original.LocalPort;
        socket.RemotePort = original.RemotePort;
        socket.State = original.State;
        CloneAddress(socket, original);
        if (socket.Network is null)
        {
            setError(PicoError.NetworkUnreachable);
            return null;
        }

        socket.Input.MaxSize = PicoSocketConstants.DefaultQueue;
        socket.Output.MaxSize = PicoSocketConstants.DefaultQueue;
        socket.Wakeup = null;
        return socket;
    }

    private int ReadTransport(PicoSocket socket, void* buffer, int length)
    {
        if (socket.Protocol!.Number == ProtocolUdp)
        {
            if (length > ushort.MaxValue)
            {
                setError(PicoError.Invalid);
                return -1;
            }
            return PicoSocketUdp.Receive(stack.Udp, socket, buffer, unchecked((ushort)length), null, null);
        }
        if (socket.Protocol.Number == ProtocolTcp)
            return tcp.Read(socket, buffer, unchecked((uint)length));
        return 0;
    }

    public int Read(PicoSocket? socket, void* buffer, int length)
    {
        if (socket is null || buffer == null || CheckSocket(socket) != 0)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateBound) == 0)
        {
            setError(PicoError.Io);
            return -1;
        }
        return ReadTransport(socket, buffer, length);
    }

    private int CheckWriteState(PicoSocket socket)
    {
        if ((socket.State & PicoSocketConstants.StateBound) == 0)
        {
            setError(PicoError.Io);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateConnected) == 0)
        {
            setError(PicoError.NotConnected);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateShutLocal) != 0)
        {
            setError(PicoError.Shutdown);
            return -1;
        }
        return 0;
    }

    public int Write(PicoSocket? socket, void* buffer, int length)
    {
        if (socket is null || buffer == null || CheckSocket(socket) != 0)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if (CheckWriteState(socket) < 0)
            return -1;
        fixed (PicoAddress* remote = &socket.RemoteAddress)
            return SendTo(socket, buffer, length, remote, socket.RemotePort);
    }

    public int Send(PicoSocket? socket, void* buffer, int length)
    {
        if (socket is null || buffer == null || CheckSocket(socket) != 0)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateConnected) == 0)
        {
            setError(PicoError.NotConnected);
            return -1;
        }
        fixed (PicoAddress* remote = &socket.RemoteAddress)
            return SendTo(socket, buffer, length, remote, socket.RemotePort);
    }

    private int CheckSendDestination(PicoSocket socket, void* destination, ushort port)
    {
        if (destination == null || port == 0)
        {
            setError(PicoError.AddressNotAvailable);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateConnected) != 0 && port != socket.RemotePort)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        return 0;
    }

    private bool GetSendSource(PicoSocket socket, void* destination, out PicoAddress source)
    {
        source = default;
#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
        {
            var address = (PicoIp4*)destination;
            if ((socket.State & PicoSocketConstants.StateConnected) != 0)
            {
                source.Ipv4 = socket.LocalAddress.Ipv4;
                if (socket.RemoteAddress.Ipv4.Address != address->Address)
                {
                    setError(PicoError.AddressNotAvailable);
                    return false;
                }
            }
            else
            {
                PicoIp4* local = ipv4Routing!.FindSource(address);
                if (local == null)
                {
                    setError(PicoError.HostUnreachable);
                    return false;
                }
                source.Ipv4 = *local;
            }
            if (source.Ipv4.Address != PicoIpv4Constants.Any)
                socket.LocalAddress.Ipv4 = source.Ipv4;
            return true;
        }
#endif
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
        {
            var address = (PicoIp6*)destination;
            if ((socket.State & PicoSocketConstants.StateConnected) != 0)
            {
                source.Ipv6 = socket.LocalAddress.Ipv6;
                PicoIp6 remote = socket.RemoteAddress.Ipv6;
                if (!new ReadOnlySpan<byte>(remote.Address, PicoConstants.Ipv6Size)
                    .SequenceEqual(new ReadOnlySpan<byte>(address->Address, PicoConstants.Ipv6Size)))
                {
                    setError(PicoError.AddressNotAvailable);
                    return false;
                }
            }
            else
            {
                PicoIp6* local = ipv6Routing!.FindSource(address);
                if (local == null)
                {
                    setError(PicoError.HostUnreachable);
                    return false;
                }
                source.Ipv6 = *local;
                if (new ReadOnlySpan<byte>(local->Address, PicoConstants.Ipv6Size).IndexOfAnyExcept((byte)0) >= 0)
                    socket.LocalAddress.Ipv6 = *local;
            }
            return true;
        }
#endif
        return false;
    }

    private PicoRemoteEndpoint* CreateEndpoint(PicoRemoteEndpoint endpoint)
    {
        try
        {
            var result = (PicoRemoteEndpoint*)NativeMemory.AllocZeroed((nuint)sizeof(PicoRemoteEndpoint));
            *result = endpoint;
            return result;
        }
        catch (OutOfMemoryException)
        {
            setError(PicoError.OutOfMemory);
            return null;
        }
    }

    private PicoRemoteEndpoint* GetSendEndpoint(PicoSocket socket, void* destination, ushort port)
    {
#if PICO_SUPPORT_UDP
        if (socket.Protocol!.Number == ProtocolUdp)
        {
#if PICO_SUPPORT_IPV6
            if (socket.Network == ipv6 && ipv6 is not null)
                return CreateEndpoint(new PicoRemoteEndpoint { Address = new PicoAddress { Ipv6 = *(PicoIp6*)destination }, Port = port });
#endif
#if PICO_SUPPORT_IPV4
            if (socket.Network == ipv4 && ipv4 is not null)
                return CreateEndpoint(new PicoRemoteEndpoint { Address = new PicoAddress { Ipv4 = *(PicoIp4*)destination }, Port = port });
#endif
        }
#endif
        return null;
    }

    private int SetSendLocalPort(PicoSocket socket)
    {
        if ((socket.State & PicoSocketConstants.StateBound) == 0)
        {
            socket.LocalPort = GetHighPort(socket.Protocol!.Number);
            if (socket.LocalPort == 0)
            {
                setError(PicoError.Invalid);
                return -1;
            }
            AlterState(socket, PicoSocketConstants.StateBound, 0, 0);
        }
        return socket.LocalPort;
    }

    private int TransportOffset(PicoSocket socket)
    {
#if PICO_SUPPORT_TCP
        if (socket.Protocol!.Number == ProtocolTcp)
            return tcpProtocol.Overhead(socket);
#endif
#if PICO_SUPPORT_UDP
        if (socket.Protocol!.Number == ProtocolUdp)
            return PicoUdpHeader.Size;
#endif
        return -1;
    }

    internal static PicoSocket ResolveSocket(void* identity) =>
        (PicoSocket)GCHandle.FromIntPtr((nint)identity).Target!;

    internal static void* GetSocketIdentity(PicoSocket socket)
    {
        if (!socket.Handle.IsAllocated)
            socket.Handle = GCHandle.Alloc(socket);
        return (void*)GCHandle.ToIntPtr(socket.Handle);
    }

    public PicoFrame* AllocateFrame(PicoSocket socket, void* device, ushort length)
    {
        PicoFrame* frame = null;
        void* identity;
        try
        {
            identity = GetSocketIdentity(socket);
#if PICO_SUPPORT_IPV6
            if (socket.Network == ipv6 && ipv6 is not null)
                frame = ipv6.Allocate(ipv6, device, length);
#endif
#if PICO_SUPPORT_IPV4
            if (socket.Network == ipv4 && ipv4 is not null)
                frame = ipv4.Allocate(ipv4, device, length);
#endif
        }
        catch (OutOfMemoryException)
        {
            setError(PicoError.OutOfMemory);
            return null;
        }
        if (frame == null)
        {
            setError(PicoError.OutOfMemory);
            return null;
        }
        frame->Payload = frame->TransportHeader;
        frame->PayloadLength = length;
        frame->Socket = identity;
        return frame;
    }

    private int TransmitOne(PicoSocket socket, void* buffer, int length, PicoAddress* source,
        PicoRemoteEndpoint* endpoint, PicoMessageInfo* messageInfo)
    {
        ushort headerOffset = unchecked((ushort)TransportOffset(socket));
        void* device;
        if (messageInfo != null)
        {
            device = messageInfo->Device;
        }
#if PICO_SUPPORT_IPV6
        else if (socket.Network == ipv6 && ipv6 is not null && endpoint != null)
        {
            PicoDevice? outputDevice = endpoint->Address.Ipv6.Address[0] == 0xff
                ? ipv6Routing!.FindLinkDevice(&source->Ipv6)
                : ipv6Routing!.FindSourceDevice(&endpoint->Address.Ipv6);
            device = outputDevice is null ? null : outputDevice.Identity;
        }
#endif
#if PICO_SUPPORT_IPV4
        else if (socket.Network == ipv4 && ipv4 is not null && endpoint != null)
        {
            PicoDevice? outputDevice = ipv4Routing!.FindSourceDevice(&endpoint->Address.Ipv4);
            device = outputDevice is null ? null : outputDevice.Identity;
        }
#endif
        else
        {
            device = GetSocketDevice(socket);
        }
        if (device == null)
            return -1;

        PicoFrame* frame = AllocateFrame(socket, device, unchecked((ushort)(length + headerOffset)));
        if (frame == null)
            return -1;
        frame->Payload += headerOffset;
        frame->PayloadLength = unchecked((ushort)length);
        tcp.UpdateFlags(frame, socket);
#if PICO_SUPPORT_IPV4FRAG
        frame->Fragment = PicoIpv4Constants.DontFragment;
#endif
        if (endpoint != null && frame->Info == null)
        {
            frame->Info = CreateEndpoint(*endpoint);
            if (frame->Info == null)
            {
                PicoFrameOperations.Discard(frame);
                return -1;
            }
        }
        if (messageInfo != null)
        {
            frame->SendTtl = messageInfo->Ttl;
            frame->SendTos = messageInfo->Tos;
            frame->LocalIp = messageInfo->LocalAddress.Ipv4;
            frame->LocalPort = messageInfo->LocalPort;
        }
        NativeMemory.Copy(buffer, frame->Payload, frame->PayloadLength);
        if (socket.Protocol!.Push(socket.Protocol, frame) > 0)
            return frame->PayloadLength;
        PicoFrameOperations.Discard(frame);
        return 0;
    }

    private int TransmitAvailableSpace(PicoSocket socket)
    {
        int transportLength;
#if PICO_SUPPORT_TCP
        if (socket.Protocol!.Number == ProtocolTcp)
            transportLength = tcpProtocol.GetSocketMss(socket);
        else
#endif
            transportLength = unchecked((ushort)GetMss(socket));
        int headerOffset = TransportOffset(socket);
        if (headerOffset < 0)
        {
            setError(PicoError.ProtocolNotSupported);
            return -1;
        }
        return transportLength - TransportOffset(socket);
    }

    private int TransmitFragments(PicoSocket socket, void* buffer, int length, PicoAddress* source,
        PicoRemoteEndpoint* endpoint, PicoMessageInfo* messageInfo)
    {
        int space = TransmitAvailableSpace(socket);
        int headerOffset = TransportOffset(socket);
        if (space < 0)
        {
            setError(PicoError.ProtocolNotSupported);
            return -1;
        }
        if (space > length)
            return TransmitOne(socket, buffer, length, source, endpoint, messageInfo);
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
            return TransmitOne(socket, buffer, space, source, endpoint, messageInfo);
#endif
#if PICO_SUPPORT_IPV4FRAG
        int written = 0;
        while (written < length)
        {
            if (length < space)
                space = length;
            if (space > length - written)
                space = length - written;
            PicoFrame* frame = AllocateFrame(socket, GetSocketDevice(socket), unchecked((ushort)(space + headerOffset)));
            if (frame == null)
                return -1;
            if (endpoint != null)
            {
                frame->Info = CreateEndpoint(*endpoint);
                if (frame->Info == null)
                {
                    PicoFrameOperations.Discard(frame);
                    return -1;
                }
            }
            frame->PayloadLength = unchecked((ushort)space);
            if (written == 0)
            {
                frame->TransportLength = unchecked((ushort)space);
                frame->Fragment = PicoIpv4Constants.MoreFragments;
                frame->Payload += headerOffset;
                space += headerOffset;
                headerOffset = 0;
            }
            else
            {
                frame->Payload = frame->TransportHeader;
                frame->Fragment = unchecked((ushort)((written + (ushort)TransportOffset(socket)) >> 3));
                if (written + frame->PayloadLength < length)
                    frame->Fragment |= PicoIpv4Constants.MoreFragments;
                else
                    frame->Fragment &= PicoIpv4Constants.FragmentMask;
            }
            NativeMemory.Copy((byte*)buffer + written, frame->Payload, frame->PayloadLength);
            tcp.UpdateFlags(frame, socket);
            if (socket.Protocol!.Push(socket.Protocol, frame) > 0)
                written += frame->PayloadLength;
            else
            {
                PicoFrameOperations.Discard(frame);
                break;
            }
        }
        return written;
#else
        return TransmitOne(socket, buffer, space, source, endpoint, messageInfo);
#endif
    }

    private int Transmit(PicoSocket socket, void* buffer, int length, PicoAddress* source,
        PicoRemoteEndpoint* endpoint, PicoMessageInfo* messageInfo)
    {
        int space = TransmitAvailableSpace(socket);
        int written = 0;
        if (space < 0)
        {
            setError(PicoError.ProtocolNotSupported);
            return -1;
        }
        if (socket.Protocol!.Number == ProtocolUdp && length > space)
            return TransmitFragments(socket, buffer, length, source, endpoint, messageInfo);
        while (written < length)
        {
            int chunk = length - written;
            if (chunk > space)
                chunk = space;
            int result = TransmitOne(socket, (byte*)buffer + written, chunk, source, endpoint, messageInfo);
            if (result <= 0)
                break;
            written += result;
            if (socket.Protocol.Number == ProtocolUdp)
                break;
        }
        return written;
    }

    public int SendToExtended(PicoSocket? socket, void* buffer, int length, void* destination,
        ushort remotePort, PicoMessageInfo* messageInfo)
    {
        if (length == 0)
            return 0;
        if (length < 0 || buffer == null || socket is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if (CheckSendDestination(socket, destination, remotePort) < 0)
            return -1;

        PicoAddress source = default;
        if (messageInfo != null && messageInfo->LocalAddress.Ipv4.Address != 0)
            source.Ipv4 = messageInfo->LocalAddress.Ipv4;
        else if (!GetSendSource(socket, destination, out source))
        {
#if PICO_SUPPORT_IPV6
            if (socket.Network?.Number == ProtocolIpv6 && messageInfo != null && messageInfo->Device != null &&
                ((PicoIp6*)destination)->Address[0] == 0xff)
                source.Ipv6 = *ipv6Routing!.FindLinkLocal(messageInfo->Device);
            else
#endif
                return -1;
        }

        PicoRemoteEndpoint* endpoint = GetSendEndpoint(socket, destination, remotePort);
        try
        {
            if (SetSendLocalPort(socket) < 0)
                return -1;
            if ((socket.State & PicoSocketConstants.StateConnected) == 0)
                socket.RemotePort = remotePort;
            return Transmit(socket, buffer, length, &source, endpoint, messageInfo);
        }
        finally
        {
            NativeMemory.Free(endpoint);
        }
    }

    public int SendTo(PicoSocket? socket, void* buffer, int length, void* destination, ushort remotePort) =>
        SendToExtended(socket, buffer, length, destination, remotePort, null);

    public int ReceiveFromExtended(PicoSocket? socket, void* buffer, int length, void* origin,
        ushort* remotePort, PicoMessageInfo* messageInfo)
    {
        if (socket is null || buffer == null || CheckSocket(socket) != 0)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateBound) == 0)
        {
            setError(PicoError.AddressNotAvailable);
            return -1;
        }
#if PICO_SUPPORT_UDP
        if (socket.Protocol!.Number == ProtocolUdp)
        {
            if (length > ushort.MaxValue)
            {
                setError(PicoError.Invalid);
                return -1;
            }
            return stack.Udp.Receive(socket, buffer, unchecked((ushort)length), origin, remotePort, messageInfo);
        }
#endif
#if PICO_SUPPORT_TCP
        if (socket.Protocol!.Number == ProtocolTcp)
        {
            if ((socket.State & PicoSocketConstants.StateShutRemote) != 0 && tcpProtocol.IsReceiveQueueEmpty(socket) != 0)
            {
                setError(PicoError.Shutdown);
                return -1;
            }
            return unchecked((int)tcpProtocol.Read(socket, buffer, unchecked((uint)length)));
        }
#endif
        return 0;
    }

    public int ReceiveFrom(PicoSocket? socket, void* buffer, int length, void* origin, ushort* remotePort) =>
        ReceiveFromExtended(socket, buffer, length, origin, remotePort, null);

    public int Receive(PicoSocket? socket, void* buffer, int length) =>
        ReceiveFrom(socket, buffer, length, null, null);

    public int GetName(PicoSocket? socket, void* localAddress, ushort* port, ushort* protocol)
    {
        if (socket is null || localAddress == null || port == null || protocol == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
        {
            *(PicoIp4*)localAddress = socket.LocalAddress.Ipv4;
            *protocol = ProtocolIpv4;
        }
        else
#endif
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
        {
            *(PicoIp6*)localAddress = socket.LocalAddress.Ipv6;
            *protocol = ProtocolIpv6;
        }
        else
#endif
        {
            setError(PicoError.Invalid);
            return -1;
        }

#if PICO_SUPPORT_IPV4 || PICO_SUPPORT_IPV6
        *port = socket.LocalPort;
        return 0;
#endif
    }

    public int GetPeerName(PicoSocket? socket, void* remoteAddress, ushort* port, ushort* protocol)
    {
        if (socket is null || remoteAddress == null || port == null || protocol == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        if ((socket.State & PicoSocketConstants.StateConnected) == 0)
        {
            setError(PicoError.NotConnected);
            return -1;
        }

#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
        {
            *(PicoIp4*)remoteAddress = socket.RemoteAddress.Ipv4;
            *protocol = ProtocolIpv4;
        }
        else
#endif
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
        {
            *(PicoIp6*)remoteAddress = socket.RemoteAddress.Ipv6;
            *protocol = ProtocolIpv6;
        }
        else
#endif
        {
            setError(PicoError.Invalid);
            return -1;
        }

#if PICO_SUPPORT_IPV4 || PICO_SUPPORT_IPV6
        *port = socket.RemotePort;
        return 0;
#endif
    }

    private ushort GetHighPort(ushort protocol)
    {
        if (false
#if PICO_SUPPORT_TCP
            || protocol == ProtocolTcp
#endif
#if PICO_SUPPORT_UDP
            || protocol == ProtocolUdp
#endif
            )
        {
            while (true)
            {
                ushort port = (ushort)((stack.Random() & 0xffffu) % (65535 - 1024) + 1024u);
                if (IsPortFree(protocol, port, null, null) != 0)
                    return BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(port) : port;
            }
        }

        return 0;
    }

    public void* GetSocketDevice(PicoSocket socket)
    {
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
        {
            fixed (PicoIp6* remote = &socket.RemoteAddress.Ipv6)
            {
                PicoDevice? device = ipv6Routing!.FindSourceDevice(remote);
                socket.Device = device is not null ? device.Identity : null;
            }
        }
#endif
#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
        {
            fixed (PicoIp4* remote = &socket.RemoteAddress.Ipv4)
            {
                PicoDevice? device = ipv4Routing!.FindSourceDevice(remote);
                socket.Device = device is not null ? device.Identity : null;
            }
        }
#endif
        return socket.Device;
    }

    public uint GetMss(PicoSocket? socket)
    {
        if (socket is null)
            return MinimumMss;
        if (socket.Device == null)
            GetSocketDevice(socket);

        uint mss = socket.Device == null ? MinimumMss : PicoDevice.FromIdentity(socket.Device).Mtu;
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
            return unchecked(mss - 40);
#endif
        return unchecked(mss - PicoIpv4Constants.HeaderSize);
    }

    public int Bind(PicoSocket? socket, void* localAddress, ushort* port)
    {
        if (socket is null || localAddress == null || port == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
        {
            var address = (PicoIp4*)localAddress;
            if (address->Address != PicoIpv4Constants.Any && ipv4Routing!.FindLinkDevice(address) is null)
            {
                setError(PicoError.Invalid);
                return -1;
            }
        }
        else
#endif
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
        {
            var address = (PicoIp6*)localAddress;
            if (new ReadOnlySpan<byte>(address->Address, PicoConstants.Ipv6Size).IndexOfAnyExcept((byte)0) >= 0 &&
                !ipv6Routing!.FindLink(address))
            {
                setError(PicoError.Invalid);
                return -1;
            }
        }
        else
#endif
        {
            setError(PicoError.Invalid);
            return -1;
        }

#if PICO_SUPPORT_IPV4 || PICO_SUPPORT_IPV6
        if (IsPortFree(socket.Protocol!.Number, *port, localAddress, socket.Network) == 0)
        {
            setError(PicoError.AddressInUse);
            return -1;
        }

        socket.LocalPort = *port;
#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
            socket.LocalAddress.Ipv4 = *(PicoIp4*)localAddress;
        else
#endif
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
            socket.LocalAddress.Ipv6 = *(PicoIp6*)localAddress;
        else
#endif
        {
            setError(PicoError.Invalid);
            return -1;
        }

        return AlterState(socket, PicoSocketConstants.StateBound, 0, 0);
#endif
    }

    public int Connect(PicoSocket? socket, void* remoteAddress, ushort remotePort)
    {
        int result = -1;
        setError(PicoError.ProtocolNotSupported);
        if (socket is null || remoteAddress == null || remotePort == 0)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        socket.RemotePort = remotePort;
        if (socket.LocalPort == 0)
        {
            socket.LocalPort = GetHighPort(socket.Protocol!.Number);
            if (socket.LocalPort == 0)
            {
                setError(PicoError.Invalid);
                return -1;
            }
        }

#if PICO_SUPPORT_IPV4
        if (socket.Network == ipv4 && ipv4 is not null)
        {
            var address = (PicoIp4*)remoteAddress;
            socket.RemoteAddress.Ipv4 = *address;
            if (socket.LocalAddress.Ipv4.Address == 0)
            {
                PicoIp4* local = ipv4Routing!.FindSource(address);
                if (local == null)
                {
                    setError(PicoError.HostUnreachable);
                    return -1;
                }
                GetSocketDevice(socket);
                socket.LocalAddress.Ipv4 = *local;
            }
        }
        else
#endif
#if PICO_SUPPORT_IPV6
        if (socket.Network == ipv6 && ipv6 is not null)
        {
            var address = (PicoIp6*)remoteAddress;
            socket.RemoteAddress.Ipv6 = *address;
            PicoIp6* local = ipv6Routing!.FindSource(address);
            if (local == null)
            {
                setError(PicoError.HostUnreachable);
                return -1;
            }
            GetSocketDevice(socket);
            socket.LocalAddress.Ipv6 = *local;
        }
        else
#endif
        {
            setError(PicoError.Invalid);
            return -1;
        }

#if PICO_SUPPORT_IPV4 || PICO_SUPPORT_IPV6
        AlterState(socket, PicoSocketConstants.StateBound, 0, 0);
#if PICO_SUPPORT_UDP
        if (socket.Protocol!.Number == ProtocolUdp)
        {
            AlterState(socket, PicoSocketConstants.StateConnected, 0, 0);
            setError(PicoError.NoError);
            result = 0;
        }
#endif
#if PICO_SUPPORT_TCP
        if (socket.Protocol!.Number == ProtocolTcp)
        {
            if (tcpProtocol.InitializeConnection(socket) == 0)
            {
                AlterState(socket, PicoSocketConstants.StateConnected | PicoSocketConstants.StateTcpSynSent,
                    PicoSocketConstants.StateClosed, 0);
                setError(PicoError.NoError);
                result = 0;
            }
            else
            {
                setError(PicoError.HostUnreachable);
            }
        }
#endif
        return result;
#endif
    }

    public int Listen(PicoSocket? socket, int backlog)
    {
#if PICO_SUPPORT_TCP
        if (socket is null || backlog < 1 || CheckSocket(socket) != 0 || socket.Protocol!.Number == ProtocolUdp)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if ((socket.State & PicoSocketConstants.StateBound) == 0)
        {
            setError(PicoError.IsConnected);
            return -1;
        }
        if (socket.Protocol.Number == ProtocolTcp)
            AlterState(socket, PicoSocketConstants.StateTcpSynSent, 0, PicoSocketConstants.StateTcpListen);
        socket.MaxBacklog = unchecked((ushort)backlog);
        return 0;
#else
        setError(PicoError.Invalid);
        return -1;
#endif
    }

    public PicoSocket? Accept(PicoSocket? socket, void* origin, ushort* port)
    {
#if PICO_SUPPORT_TCP
        if (socket is null || origin == null || port == null)
        {
            setError(PicoError.Invalid);
            return null;
        }
        setError(PicoError.Invalid);
        if ((socket.State & PicoSocketConstants.StateBound) == 0 || socket.Protocol!.Number == ProtocolUdp)
            return null;
        if (socket.TcpState == PicoSocketConstants.StateTcpListen)
        {
            setError(PicoError.Again);
            if (socket.LocalPort == 0)
            {
                foreach (PicoTreeNode node in TcpTable.Traverse())
                {
                    if (node.Key is PicoSocketPort entry)
                    {
                        PicoSocket? child = AcceptFromPort(socket, entry, origin, port);
                        if (child is not null)
                            return child;
                    }
                }
            }
            else if (GetPort(ProtocolTcp, socket.LocalPort) is { } entry)
            {
                return AcceptFromPort(socket, entry, origin, port);
            }
        }
#else
        setError(PicoError.Invalid);
#endif
        return null;
    }

#if PICO_SUPPORT_TCP
    private PicoSocket? AcceptFromPort(PicoSocket listener, PicoSocketPort entry, void* origin, ushort* port)
    {
        foreach (PicoTreeNode node in entry.Sockets.Traverse())
        {
            if (node.Key is not PicoSocket child || child.Parent != listener ||
                child.TcpState != PicoSocketConstants.StateTcpEstablished)
                continue;

            child.Parent = null;
            setError(PicoError.NoError);
#if PICO_SUPPORT_IPV6
            if (listener.Network == ipv6 && ipv6 is not null)
                *(PicoIp6*)origin = child.RemoteAddress.Ipv6;
            else
#endif
                *(PicoIp4*)origin = child.RemoteAddress.Ipv4;
            *port = child.RemotePort;
            listener.PendingConnections--;
            return child;
        }
        return null;
    }
#endif

    public int SetOption(PicoSocket? socket, int option, void* value)
    {
        if (socket is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if (socket.Protocol!.Number == ProtocolTcp)
            return tcp.SetOption(socket, option, value);
        if (socket.Protocol.Number == ProtocolUdp)
#if PICO_SUPPORT_UDP
            return udp.SetOption(socket, option, value);
#else
            return PicoSocketUdp.SetOption(socket, option, value);
#endif

        setError(PicoError.ProtocolNotSupported);
        return -1;
    }

    public int GetOption(PicoSocket? socket, int option, void* value)
    {
        if (socket is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        if (socket.Protocol!.Number == ProtocolTcp)
            return tcp.GetOption(socket, option, value);
        if (socket.Protocol.Number == ProtocolUdp)
#if PICO_SUPPORT_UDP
            return udp.GetOption(socket, option, value);
#else
            return PicoSocketUdp.GetOption(socket, option, value);
#endif

        setError(PicoError.ProtocolNotSupported);
        return -1;
    }

    public int Shutdown(PicoSocket? socket, int mode)
    {
        if (socket is null || (socket.State & PicoSocketConstants.StateClosed) != 0)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        if ((socket.State & PicoSocketConstants.StateBound) == 0)
        {
            CollectSocket(socket);
            return 0;
        }

        const int readWrite = PicoSocketConstants.ShutdownRead | PicoSocketConstants.ShutdownWrite;
#if PICO_SUPPORT_UDP
        if (socket.Protocol!.Number == ProtocolUdp)
        {
            if ((mode & readWrite) == readWrite)
                AlterState(socket, PicoSocketConstants.StateClosed,
                    PicoSocketConstants.StateClosing | PicoSocketConstants.StateBound | PicoSocketConstants.StateConnected, 0);
            else if ((mode & PicoSocketConstants.ShutdownRead) != 0)
                AlterState(socket, 0, PicoSocketConstants.StateBound, 0);
        }
#endif
#if PICO_SUPPORT_TCP
        if (socket.Protocol!.Number == ProtocolTcp)
        {
            if ((mode & readWrite) == readWrite)
            {
                AlterState(socket, PicoSocketConstants.StateShutLocal | PicoSocketConstants.StateShutRemote, 0, 0);
                tcpProtocol.NotifyClosing(socket);
            }
            else if ((mode & PicoSocketConstants.ShutdownWrite) != 0)
            {
                AlterState(socket, PicoSocketConstants.StateShutLocal, 0, 0);
                tcpProtocol.NotifyClosing(socket);
            }
            else if ((mode & PicoSocketConstants.ShutdownRead) != 0)
            {
                AlterState(socket, PicoSocketConstants.StateShutRemote, 0, 0);
            }
        }
#endif
        return 0;
    }

    public int Close(PicoSocket? socket)
    {
        if (socket is null)
            return -1;
#if PICO_SUPPORT_TCP
        if (socket.Protocol!.Number == ProtocolTcp && tcpProtocol.CheckListenClose(socket) == 0)
            return 0;
#endif
        return Shutdown(socket, PicoSocketConstants.ShutdownRead | PicoSocketConstants.ShutdownWrite);
    }

    private int DeliverTransport(PicoProtocol protocol, PicoSocketPort port, PicoFrame* frame)
    {
#if PICO_SUPPORT_TCP
        if (protocol.Number == ProtocolTcp)
            return tcp.Deliver(port, frame);
#endif
#if PICO_SUPPORT_UDP
        if (protocol.Number == ProtocolUdp)
            return udp.Deliver(port, frame, discardOnFailure: false);
#endif
        return -1;
    }

    private int Deliver(PicoProtocol protocol, PicoFrame* frame, ushort localPort)
    {
        if (frame->TransportHeader == null)
            return -1;
        PicoSocketPort? port = GetPort(protocol.Number, localPort);
        if (port is not null && DeliverTransport(protocol, port, frame) == 0)
            return 0;
        port = GetPort(protocol.Number, 0);
        if (port is null)
        {
            ushort number = BitConverter.IsLittleEndian ? System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(localPort) : localPort;
            Debug.WriteLine($"No such port {number}");
            return -1;
        }
        return DeliverTransport(protocol, port, frame);
    }

    private int CheckTransportCrc(PicoFrame* frame)
    {
#if PICO_SUPPORT_CRC
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        switch (header->Protocol)
        {
#if PICO_SUPPORT_TCP
            case ProtocolTcp:
                if (tcpProtocol.Checksum(frame) != 0)
                {
                    Debug.WriteLine("TCP CRC: validation failed!");
                    PicoFrameOperations.Discard(frame);
                    return 0;
                }
                break;
#endif
#if PICO_SUPPORT_UDP
            case ProtocolUdp:
                var datagram = (PicoUdpHeader*)frame->TransportHeader;
                if (datagram->Checksum != 0)
                {
                    ushort checksum = 1;
#if PICO_SUPPORT_IPV4
                    if (PicoProtocol.IsIpv4(frame))
                        checksum = stack.Udp.ChecksumIpv4(frame);
#endif
#if PICO_SUPPORT_IPV6
                    if (PicoProtocol.IsIpv6(frame))
                        checksum = stack.Udp.ChecksumIpv6(frame);
#endif
                    if (checksum != 0)
                    {
                        PicoFrameOperations.Discard(frame);
                        return 0;
                    }
                }
                break;
#endif
        }
#endif
        return 1;
    }

    public int ProcessTransportInput(PicoProtocol protocol, PicoFrame* frame)
    {
        var header = (PicoTransportAddress*)frame->TransportHeader;
        if (header == null)
        {
            setError(PicoError.Fault);
            return -1;
        }
        int result = CheckTransportCrc(frame);
        if (result < 1)
            return result;
        result = 0;
        if (Deliver(protocol, frame, header->DestinationPort) == 0)
            return result;

        if (!frame->IsBroadcast)
        {
            Debug.WriteLine("Socket not found...");
            stack.NotifySocketUnreachable(frame);
            result = -1;
            setError(PicoError.NoEntry);
        }
        PicoFrameOperations.Discard(frame);
        return result;
    }

    private void SetTransportError(int code)
    {
        setError(code switch
        {
            PICO_ICMP_UNREACH_NET or PICO_ICMP_UNREACH_NET_UNKNOWN => PicoError.NetworkUnreachable,
            PICO_ICMP_UNREACH_HOST or PICO_ICMP_UNREACH_NET_PROHIB or PICO_ICMP_UNREACH_HOST_PROHIB => PicoError.HostUnreachable,
            PICO_ICMP_UNREACH_PROTOCOL => PicoError.NoProtocolOption,
            PICO_ICMP_UNREACH_PORT => PicoError.ConnectionRefused,
            PICO_ICMP_UNREACH_HOST_UNKNOWN => PicoError.HostDown,
            PICO_ICMP_UNREACH_ISOLATED => PicoError.NoNetwork,
            _ => PicoError.OperationNotSupported,
        });
    }

    public int TransportError(PicoFrame* frame, byte protocol, int code)
    {
        int result = -1;
        var header = (PicoTransportAddress*)frame->TransportHeader;
        PicoSocketPort? port = null;
        switch (protocol)
        {
#if PICO_SUPPORT_UDP
            case ProtocolUdp:
                port = GetPort(protocol, header->SourcePort);
                break;
#endif
#if PICO_SUPPORT_TCP
            case ProtocolTcp:
                port = GetPort(protocol, header->SourcePort);
                break;
#endif
        }

        try
        {
            if (port is not null)
            {
                result = 0;
                foreach (PicoTreeNode node in port.Sockets.Traverse())
                {
                    var socket = (PicoSocket)node.Key!;
                    if (header->DestinationPort != socket.RemotePort)
                        continue;
                    if (socket.Wakeup is { } wakeup)
                    {
                        SetTransportError(code);
                        socket.State |= PicoSocketConstants.StateShutRemote;
                        wakeup(PicoSocketConstants.EventError, socket);
                    }
                    break;
                }
            }
            return result;
        }
        finally
        {
            PicoFrameOperations.Discard(frame);
        }
    }

    private static PicoSocketPort? NextPort(PicoTree table, ref PicoTreeNode? index)
    {
        index = PicoTree.Next(index);
        if (index?.Key is not PicoSocketPort)
            index = PicoTree.FirstNode(table.Root);
        return (PicoSocketPort?)index.Key;
    }

    private static int LoopUdp(int score)
    {
#if PICO_SUPPORT_UDP
        if (_nextUdpPort is null)
        {
            _nextUdpIndex = PicoTree.FirstNode(UdpTable.Root);
            _nextUdpPort = (PicoSocketPort?)_nextUdpIndex.Key;
        }

        PicoSocketPort? start = _nextUdpPort;
        while (score > SocketLoopMinimum && _nextUdpPort is { } port)
        {
            PicoProtocol protocol = PicoUdp.Protocol;
            foreach (PicoTreeNode node in port.Sockets.Traverse())
            {
                var socket = (PicoSocket)node.Key!;
                while (score > 0)
                {
                    PicoFrame* frame = socket.Output.Dequeue();
                    if (frame == null)
                        break;
                    protocol.Push(protocol, frame);
                    score--;
                }
                if (score <= 0)
                    break;
            }

            _nextUdpPort = NextPort(UdpTable, ref _nextUdpIndex);
            if (_nextUdpPort == start)
                break;
        }
#endif
        return score;
    }

#if PICO_SUPPORT_TCP
    private int CheckSocketSanity(PicoSocket socket)
    {
        if (socket.TcpState == PicoSocketConstants.StateTcpSynReceived &&
            unchecked(stack.TimeMilliseconds() - socket.Timestamp) >= PicoSocketConstants.BoundTimeout)
            return -1;
        return 0;
    }
#endif

    private int LoopTcp(int score)
    {
#if PICO_SUPPORT_TCP
        if (_nextTcpPort is null)
        {
            _nextTcpIndex = PicoTree.FirstNode(TcpTable.Root);
            _nextTcpPort = (PicoSocketPort?)_nextTcpIndex.Key;
        }

        PicoSocketPort? start = _nextTcpPort;
        while (score > SocketLoopMinimum && _nextTcpPort is { } port)
        {
            bool completed = true;
            foreach (PicoTreeNode node in port.Sockets.TraverseSafe())
            {
                var socket = (PicoSocket)node.Key!;
                score = tcpProtocol.Output(socket, score);
                if (socket.PendingEvents != 0 && socket.Wakeup is { } wakeup)
                {
                    wakeup(socket.PendingEvents, socket);
                    if (socket.Parent is null)
                        socket.PendingEvents = 0;
                }

                if (score <= 0)
                {
                    score = 0;
                    completed = false;
                    break;
                }
                if (CheckSocketSanity(socket) < 0)
                {
                    Delete(socket);
                    _nextTcpIndex = null;
                    _nextTcpPort = null;
                    completed = false;
                    break;
                }
            }

            if (_nextTcpIndex is null || !completed)
                break;
            _nextTcpPort = NextPort(TcpTable, ref _nextTcpIndex);
            if (_nextTcpPort == start)
                break;
        }
#endif
        return score;
    }

    public int Loop(int score)
    {
        score = LoopUdp(score);
        return LoopTcp(score);
    }

    PicoSocket? IPicoSocketOperations.Find(ushort local, ushort remote) => Find(local, remote);
    int IPicoSocketOperations.IsPortFree(ushort protocol, ushort port, void* address, PicoProtocol network) =>
        IsPortFree(protocol, port, address, network);
    PicoSocketPort? IPicoSocketOperations.GetPort(ushort protocol, ushort port) => GetPort(protocol, port);
    int IPicoSocketOperations.Count(byte protocol) => Count(protocol);

    internal static int Count(byte protocol)
    {
        int count = 0;
        if (protocol == 0 || protocol == ProtocolTcp)
        {
            foreach (PicoTreeNode portNode in TcpTable.Traverse())
            {
                if (portNode.Key is PicoSocketPort port)
                    foreach (PicoTreeNode _ in port.Sockets.Traverse())
                        count++;
            }
        }
        if (protocol == 0 || protocol == ProtocolUdp)
        {
            foreach (PicoTreeNode portNode in UdpTable.Traverse())
            {
                if (portNode.Key is PicoSocketPort port)
                    foreach (PicoTreeNode _ in port.Sockets.Traverse())
                        count++;
            }
        }
        return count;
    }

    public void Deinitialize()
    {
        _nextUdpPort = null;
        _nextTcpPort = null;
        _nextUdpIndex = null;
        _nextTcpIndex = null;
        DeinitializeTable(UdpTable);
        DeinitializeTable(TcpTable);
        while (_pendingCollection.Count > 0)
        {
            KeyValuePair<uint, PicoSocket> pending = _pendingCollection.First();
            _pendingCollection.Remove(pending.Key);
            CollectSocket(pending.Value);
        }
    }

    private void DeinitializeTable(PicoTree table)
    {
        foreach (PicoTreeNode portNode in table.TraverseSafe())
        {
            var port = (PicoSocketPort)portNode.Key!;
            foreach (PicoTreeNode node in port.Sockets.TraverseSafe())
                DeleteImmediate((PicoSocket)node.Key!);
            if (table.FindKey(port) is not null)
                table.Delete(port);
        }
    }
}
#endif
