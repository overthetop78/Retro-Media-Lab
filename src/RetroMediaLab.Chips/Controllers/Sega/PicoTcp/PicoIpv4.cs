using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoAddressing;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_IPV4
internal sealed unsafe class PicoIpv4(Action<PicoError> setError) : IPicoIpv4Protocol
{
    private static readonly PicoProtocol Protocol = CreateProtocol();
    private static PicoIpv4? _protocolIpv4;
    private static PicoStack? _protocolStack;
    private static PicoFragments? _protocolFragments;
    private IPicoSocketOperations? _sockets;
    private static ushort _progressiveId = 0x91c0;
    private static PicoError _routeError;
    private static readonly PicoTree Routes = new(CompareRoute, error => _routeError = (PicoError)error);
    private static readonly PicoIpv4Route[] DefaultBroadcastRoute = CreateDefaultBroadcastRoute();
    private static PicoError _linkError;
    private static readonly PicoTree DeviceLinks = new(CompareLink, error => _linkError = (PicoError)error);
    private static ushort _lastForwardedId;
    private static ushort _lastForwardedProtocol;
    private static PicoIp4 _lastForwardedSource;
    private static PicoIp4 _lastForwardedDestination;
#if PICO_SUPPORT_MCAST
    private static PicoIpv4Link* _defaultMulticastLink;
    private static readonly PicoIp4 AllMulticastHosts = new() { Address = NetworkOrder(0xe0000001) };
    private static readonly PicoIp4 MulticastNetwork = new() { Address = NetworkOrder(0xe0000000) };
    private static readonly PicoIp4 MulticastNetmask = new() { Address = NetworkOrder(0xf0000000) };
#endif

    private static uint NetworkOrder(uint value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;

    internal PicoProtocol BindProtocol(PicoStack stack, PicoFragments fragments, IPicoSocketOperations sockets)
    {
        _protocolIpv4 = this;
        _protocolStack = stack;
        _protocolFragments = fragments;
        _sockets = sockets;
        return Protocol;
    }

    internal void UnbindProtocol()
    {
        if (ReferenceEquals(_protocolIpv4, this))
        {
            _protocolIpv4 = null;
            _protocolStack = null;
            _protocolFragments = null;
        }

        _sockets = null;
    }

    private static PicoProtocol CreateProtocol()
    {
        var protocol = new PicoProtocol
        {
            Number = ProtocolIpv4,
            Layer = PicoProtocolLayer.Network,
            Allocate = static (_, device, size) => Allocate(device, size),
            ProcessInput = static (_, frame) => _protocolIpv4!.ProcessInput(_protocolStack!, _protocolFragments!, frame),
            ProcessOutput = static (_, frame) => ProcessOutput(_protocolStack!, frame),
            Push = static (_, frame) => _protocolIpv4!.PushSocketFrame(frame),
            Input = new PicoQueue(),
            Output = new PicoQueue(),
        };
        "ipv4"u8.CopyTo(protocol.Name);
        return protocol;
    }

    private static int ProcessOutput(PicoStack stack, PicoFrame* frame)
    {
        frame->Start = frame->NetworkHeader;
        return stack.SendDatalink(frame);
    }

    private static PicoFrame* Allocate(void* device, ushort size)
    {
        ushort totalSize = unchecked((ushort)(size + PicoIpv4Constants.HeaderSize));
#if PICO_SUPPORT_ETH
        PicoProtocol ethernet = _protocolStack!.Ethernet.Protocol;
        PicoFrame* frame = ethernet.Allocate(ethernet, device, totalSize);
#else
        PicoFrame* frame = PicoFrameOperations.Allocate(totalSize);
#endif
        if (frame == null)
            return null;

        frame->NetworkLength = (ushort)PicoIpv4Constants.HeaderSize;
        frame->TransportHeader = frame->NetworkHeader + PicoIpv4Constants.HeaderSize;
        frame->TransportLength = size;
        frame->Length = size + PicoIpv4Constants.HeaderSize;
        return frame;
    }

    internal static int Compare(PicoIp4* left, PicoIp4* right)
    {
        if (left->Address < right->Address)
            return -1;
        if (left->Address > right->Address)
            return 1;

        return 0;
    }

    internal int ToString(byte* buffer, uint address)
    {
        byte* octets = (byte*)&address;
        if (buffer == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        for (int i = 0; i < PicoConstants.Ipv4Size; i++)
        {
            if (octets[i] > 99)
            {
                *buffer++ = (byte)('0' + octets[i] / 100);
                *buffer++ = (byte)('0' + octets[i] % 100 / 10);
                *buffer++ = (byte)('0' + octets[i] % 100 % 10);
            }
            else if (octets[i] > 9)
            {
                *buffer++ = (byte)('0' + octets[i] / 10);
                *buffer++ = (byte)('0' + octets[i] % 10);
            }
            else
            {
                *buffer++ = (byte)('0' + octets[i]);
            }

            if (i < 3)
                *buffer++ = (byte)'.';
        }

        *buffer = 0;
        return 0;
    }

    private int CheckNullArguments(byte* text, uint* address)
    {
        if (text == null || address == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        return 0;
    }

    internal int FromString(byte* text, uint* address)
    {
        byte* octets = stackalloc byte[PicoConstants.Ipv4Size];
        new Span<byte>(octets, PicoConstants.Ipv4Size).Clear();
        int count = 0;
        byte character;

        if (CheckNullArguments(text, address) < 0)
            return -1;

        while ((character = *text++) != 0 && count < PicoConstants.Ipv4Size)
        {
            if (character >= '0' && character <= '9')
                octets[count] = unchecked((byte)(10 * octets[count] + character - '0'));
            else if (character == '.')
                count++;
            else
                return -1;
        }

        if (count == 1)
        {
            octets[3] = octets[1];
            octets[1] = 0;
            octets[2] = 0;
        }
        else if (count == 2)
        {
            octets[3] = octets[2];
            octets[2] = 0;
        }
        else if (count != 3)
        {
            return -1;
        }

        *address = Unsafe.ReadUnaligned<uint>(octets);
        return 0;
    }

    internal int IsValidNetmask(uint mask)
    {
        int count = 0;
        bool end = false;
        uint swappedMask = BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(mask) : mask;

        for (int i = 0; i < 32; i++)
        {
            if (((swappedMask << i) & 0x80000000) != 0)
            {
                if (end)
                {
                    setError(PicoError.Invalid);
                    return -1;
                }

                count++;
            }
            else
            {
                end = true;
            }
        }

        return count;
    }

    internal static int IsUnicast(uint address)
    {
        byte* octets = (byte*)&address;
        if ((octets[0] & 0xe0) == 0xe0)
            return 0;

        return 1;
    }

    internal static int IsMulticast(uint address)
    {
        byte* octets = (byte*)&address;
        if (octets[0] != 0xff && (octets[0] & 0xe0) == 0xe0)
            return 1;

        return 0;
    }

    internal static int IsLoopback(uint address)
    {
        byte* octets = (byte*)&address;
        if (octets[0] == 0x7f)
            return 1;

        return 0;
    }

    private static bool IsInvalidLoopback(uint address, PicoDevice? device) =>
        IsLoopback(address) != 0 &&
        (device is null || !device.Name.AsSpan(0, 5).SequenceEqual("loop\0"u8));

    internal static int IsValidSource(uint address, PicoDevice? device)
    {
        if (IsBroadcast(address) != 0)
        {
            Debug.WriteLine($"Source is a broadcast address, discard packet {address:x8}");
            return 0;
        }
        if (IsMulticast(address) != 0)
        {
            Debug.WriteLine("Source is a multicast address, discard packet");
            return 0;
        }
        if (IsInvalidLoopback(address, device))
        {
            Debug.WriteLine("Source is a loopback address, discard packet");
            return 0;
        }

        return 1;
    }

    private static int Checksum(PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (header == null)
            return -1;

        header->Checksum = 0;
        ushort checksum = PicoFrameOperations.Checksum(header, frame->NetworkLength);
        header->Checksum = BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(checksum) : checksum;
        return 0;
    }

    private static int CheckCrc(PicoFrame* frame)
    {
#if PICO_SUPPORT_CRC
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        ushort checksum = PicoFrameOperations.Checksum(header, frame->NetworkLength);
        ushort invalid = BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(checksum) : checksum;
        if (invalid != 0)
        {
            Debug.WriteLine("IP: checksum failed!");
            PicoFrameOperations.Discard(frame);
            return 0;
        }
#endif
        return 1;
    }

    private static int CompareLink(object left, object right)
    {
        var a = (PicoIpv4Link*)(nint)left;
        var b = (PicoIpv4Link*)(nint)right;
        int comparison = Compare(&a->Address, &b->Address);
        if (comparison != 0)
            return comparison;

        if (a->Device != null && b->Device != null &&
            a->Address.Address == PicoConstants.Ipv4Any && b->Address.Address == PicoConstants.Ipv4Any)
        {
            if ((nuint)a->Device < (nuint)b->Device)
                return -1;
            if ((nuint)a->Device > (nuint)b->Device)
                return 1;
        }

        return 0;
    }

    private static int ProcessBroadcastInput(PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
#if PICO_SUPPORT_UDP
        if (IsBroadcast(header->Destination.Address) != 0 && header->Protocol == ProtocolUdp)
        {
            frame->Flags |= PicoFrame.Broadcast;
            PicoUdp.Protocol.Input.Enqueue(frame);
            return 1;
        }
#endif
#if PICO_SUPPORT_ICMP4
        if (IsBroadcast(header->Destination.Address) != 0 && header->Protocol == ProtocolIcmp4)
        {
            frame->Flags |= PicoFrame.Broadcast;
            PicoIcmp4.Protocol.Input.Enqueue(frame);
            return 1;
        }
#endif
        return 0;
    }

    private static int ProcessMulticastInput(PicoStack stack, PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (IsMulticast(header->Destination.Address) != 0)
        {
#if PICO_SUPPORT_IGMP && PICO_SUPPORT_MCAST
            if (header->Protocol == ProtocolIgmp)
            {
                stack.ReceiveTransport(frame, ProtocolIgmp);
                return 1;
            }
#if PICO_SUPPORT_UDP
            if (FilterMulticast(frame) == 0 && header->Protocol == ProtocolUdp)
            {
                PicoUdp.Protocol.Input.Enqueue(frame);
                return 1;
            }
#endif
#endif
            PicoFrameOperations.Discard(frame);
            return 1;
        }

        return 0;
    }

    private int ProcessLocalUnicastInput(PicoStack stack, PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        PicoIpv4Link test = new() { Address = new PicoIp4 { Address = PicoConstants.Ipv4Any } };
        if (FindLinkDevice(&header->Destination) != null)
        {
            setError(PicoError.ProtocolNotSupported);
            stack.ReceiveTransport(frame, header->Protocol);
            return 1;
        }
        if (PicoDevice.FromIdentity(frame->Device).Proxied != 0)
        {
            stack.ReceiveTransport(frame, header->Protocol);
            return 1;
        }
        if (DeviceLinks.FindKey((nint)(&test)) is not null)
        {
#if PICO_SUPPORT_UDP
            PicoUdp.Protocol.Input.Enqueue(frame);
            return 1;
#endif
        }

        return 0;
    }

    private void TryForward(PicoStack stack, PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (IsBroadcast(header->Destination.Address) != 0 || frame->IsBroadcast)
            PicoFrameOperations.Discard(frame);
        else if (Forward(stack, frame) != 0)
            PicoFrameOperations.Discard(frame);
    }

    private static ushort NetworkOrder(ushort value) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;

    internal int ProcessInput(PicoStack stack, PicoFragments fragments, PicoFrame* frame)
    {
        byte optionLength = 0;
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        ushort maximumAllowed = unchecked((ushort)((int)frame->BufferLength -
            (frame->NetworkHeader - frame->Buffer) - PicoIpv4Constants.HeaderSize));
        if (header == null)
            return -1;

        if ((header->VersionHeaderLength & 0x0f) > 5)
            optionLength = (byte)(4 * ((header->VersionHeaderLength & 0x0f) - 5));

        frame->TransportHeader = frame->NetworkHeader + PicoIpv4Constants.HeaderSize + optionLength;
        frame->TransportLength = unchecked((ushort)(NetworkOrder(header->Length) - PicoIpv4Constants.HeaderSize - optionLength));
        frame->NetworkLength = (ushort)(PicoIpv4Constants.HeaderSize + optionLength);
#if PICO_SUPPORT_IPV4FRAG || PICO_SUPPORT_IPV6FRAG
        frame->Fragment = NetworkOrder(header->Fragment);
#endif
        if (frame->TransportLength > maximumAllowed)
        {
            PicoFrameOperations.Discard(frame);
            return 0;
        }

        int result = CheckCrc(frame);
        if (result < 1)
            return result;

        PicoDevice? device = frame->Device != null ? PicoDevice.FromIdentity(frame->Device) : null;
        if (IsValidSource(header->Source.Address, device) == 0)
        {
            PicoFrameOperations.Discard(frame);
            return 0;
        }

#if PICO_SUPPORT_IPV4FRAG || PICO_SUPPORT_IPV6FRAG
        if ((frame->Fragment & PicoIpv4Constants.Evil) != 0)
        {
            NotifyParameterProblem(stack, frame);
            PicoFrameOperations.Discard(frame);
            return 0;
        }
#endif
        if ((header->VersionHeaderLength & 0x0f) < 5)
        {
            NotifyParameterProblem(stack, frame);
            PicoFrameOperations.Discard(frame);
            return 0;
        }
#if PICO_SUPPORT_IPV4FRAG || PICO_SUPPORT_IPV6FRAG
        if ((frame->Fragment & (PicoIpv4Constants.MoreFragments | PicoIpv4Constants.FragmentMask)) != 0)
        {
#if PICO_SUPPORT_IPV4FRAG
            fragments.ProcessIpv4(header, frame, header->Protocol);
#endif
            PicoFrameOperations.Discard(frame);
            return 0;
        }
#endif

        if (ProcessBroadcastInput(frame) > 0)
            return 0;
        if (ProcessMulticastInput(stack, frame) > 0)
            return 0;
        if (ProcessLocalUnicastInput(stack, frame) > 0)
            return 0;

        TryForward(stack, frame);
        return 0;
    }

    private static void NotifyParameterProblem(PicoStack stack, PicoFrame* frame)
    {
#if PICO_SUPPORT_ICMP4 && PICO_SUPPORT_ETH
        ((IPicoEthernetStack)stack).Icmp4ParameterProblem(frame, 0);
#endif
    }

    private static int CompareRoute(object left, object right)
    {
        var a = (PicoIpv4Route*)(nint)left;
        var b = (PicoIpv4Route*)(nint)right;
        uint leftMask = BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(a->Netmask.Address) : a->Netmask.Address;
        uint rightMask = BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(b->Netmask.Address) : b->Netmask.Address;
        if (leftMask < rightMask)
            return -1;
        if (rightMask < leftMask)
            return 1;

        int comparison = Compare(&a->Destination, &b->Destination);
        if (comparison != 0)
            return comparison;
        if (a->Metric < b->Metric)
            return -1;
        if (a->Metric > b->Metric)
            return 1;
        return 0;
    }

    private static PicoIpv4Route[] CreateDefaultBroadcastRoute()
    {
        PicoIpv4Route[] route = GC.AllocateArray<PicoIpv4Route>(1, pinned: true);
        route[0] = new PicoIpv4Route
        {
            Destination = new PicoIp4 { Address = PicoConstants.Ipv4Broadcast },
            Netmask = new PicoIp4 { Address = PicoConstants.Ipv4Broadcast },
            Metric = 1000,
        };
        return route;
    }

    private static PicoIpv4Route* FindDefaultBroadcastRoute()
    {
        fixed (PicoIpv4Route* route = DefaultBroadcastRoute)
            return route;
    }

    private static PicoIpv4Route* FindRoute(PicoIp4* address)
    {
        if (address->Address == PicoConstants.Ipv4Any)
            return null;

        if (address->Address != PicoConstants.Ipv4Broadcast)
        {
            foreach (PicoTreeNode node in Routes.TraverseReverse())
            {
                var route = (PicoIpv4Route*)(nint)node.Key!;
                if ((address->Address & route->Netmask.Address) == route->Destination.Address)
                    return route;
            }

            return null;
        }

        return FindDefaultBroadcastRoute();
    }

    internal PicoIp4 GetRouteGateway(PicoIp4* address)
    {
        PicoIp4 empty = default;
        if (address == null)
        {
            setError(PicoError.Invalid);
            return empty;
        }

        PicoIpv4Route* route = FindRoute(address);
        if (route == null)
        {
            setError(PicoError.HostUnreachable);
            return empty;
        }

        return route->Gateway;
    }

    internal PicoIp4* FindSource(PicoIp4* destination)
    {
        PicoIp4* source = null;
        if (destination == null)
        {
            setError(PicoError.Invalid);
            return null;
        }

        PicoIpv4Route* route = FindRoute(destination);
        if (route != null && route->Link != null)
            source = &route->Link->Address;
        else
            setError(PicoError.HostUnreachable);

        return source;
    }

    internal PicoDevice? FindSourceDevice(PicoIp4* destination)
    {
        PicoDevice? device = null;
        if (destination == null)
        {
            setError(PicoError.Invalid);
            return null;
        }

        PicoIpv4Route* route = FindRoute(destination);
        if (route != null && route->Link != null)
            device = route->Link->Device == null ? null : PicoDevice.FromIdentity(route->Link->Device);
        else
            setError(PicoError.HostUnreachable);

        return device;
    }

    [Conditional("DEBUG_ROUTE")]
    private static void DebugRoute()
    {
        int hostCount = 0;
        Debug.WriteLine("==== ROUTING TABLE =====");
        foreach (PicoTreeNode node in Routes.Traverse())
        {
            var route = (PicoIpv4Route*)(nint)node.Key!;
            PicoDevice device = PicoDevice.FromIdentity(route->Link->Device);
            int nameLength = Array.IndexOf(device.Name, (byte)0);
            string name = System.Text.Encoding.ASCII.GetString(device.Name.AsSpan(0, nameLength < 0 ? device.Name.Length : nameLength));
            Debug.WriteLine($"Route to {route->Destination.Address:x8}/{route->Netmask.Address:x8}, gw {route->Gateway.Address:x8}, dev: {name}, metric: {unchecked((int)route->Metric)}");
            if (route->Netmask.Address == uint.MaxValue)
                hostCount++;
        }

        Debug.WriteLine($"================ total HOST nodes: {hostCount} ======");
    }

    internal int AddRoute(PicoIp4 address, PicoIp4 netmask, PicoIp4 gateway, int metric, PicoIpv4Link* link)
    {
        PicoIpv4Route test = new() { Destination = address, Netmask = netmask, Metric = unchecked((uint)metric) };
        if (Routes.FindKey((nint)(&test)) is not null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        PicoIpv4Route* added;
        try
        {
            added = (PicoIpv4Route*)NativeMemory.AllocZeroed((nuint)sizeof(PicoIpv4Route));
        }
        catch (OutOfMemoryException)
        {
            setError(PicoError.OutOfMemory);
            return -1;
        }

        bool inserted = false;
        try
        {
            added->Destination = address;
            added->Netmask = netmask;
            added->Gateway = gateway;
            added->Metric = unchecked((uint)metric);
            if (gateway.Address == 0)
            {
                added->Link = link;
            }
            else
            {
                PicoIpv4Route* route = FindRoute(&gateway);
                if (route == null)
                {
                    setError(PicoError.HostUnreachable);
                    return -1;
                }

                if (route->Gateway.Address != 0)
                {
                    setError(PicoError.NetworkUnreachable);
                    return -1;
                }

                added->Link = route->Link;
            }

            if (added->Link == null)
            {
                setError(PicoError.Invalid);
                return -1;
            }

            if (Routes.Insert((nint)added) is not null)
            {
                Debug.WriteLine("IPv4: Failed to insert route in tree");
                setError(_routeError);
                return -1;
            }

            inserted = true;
            DebugRoute();
            return 0;
        }
        finally
        {
            if (!inserted)
                NativeMemory.Free(added);
        }
    }

    internal int DeleteRoute(PicoIp4 address, PicoIp4 netmask, int metric)
    {
        PicoIpv4Route test = new() { Destination = address, Netmask = netmask, Metric = unchecked((uint)metric) };
        if (Routes.FindKey((nint)(&test)) is nint found)
        {
            Routes.Delete(found);
            NativeMemory.Free((void*)found);
            DebugRoute();
            return 0;
        }

        setError(PicoError.Invalid);
        return -1;
    }

    internal int AddLink(PicoDevice? device, PicoIp4 address, PicoIp4 netmask)
    {
        if (device is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        PicoIpv4Link test = new() { Device = device.Identity, Address = address, Netmask = netmask };
        if (DeviceLinks.FindKey((nint)(&test)) is not null)
        {
            setError(PicoError.AddressInUse);
            return -1;
        }

        PicoIpv4Link* added = null;
        bool inserted = false;
        try
        {
            try
            {
                added = (PicoIpv4Link*)NativeMemory.AllocZeroed((nuint)sizeof(PicoIpv4Link));
                *added = test;
#if PICO_SUPPORT_MCAST
                var groups = new PicoTree(CompareMulticastGroups, error => _linkError = (PicoError)error);
                added->MulticastGroups = (void*)GCHandle.ToIntPtr(GCHandle.Alloc(groups));
#endif
            }
            catch (OutOfMemoryException)
            {
                Debug.WriteLine("IPv4: Out of memory!");
                setError(PicoError.OutOfMemory);
                return -1;
            }

            if (DeviceLinks.Insert((nint)added) is not null)
            {
                Debug.WriteLine("IPv4: Failed to insert link in tree");
                setError(_linkError);
                return -1;
            }

            inserted = true;
#if PICO_SUPPORT_MCAST
            if (_defaultMulticastLink == null)
            {
                _defaultMulticastLink = added;
                AddRoute(MulticastNetwork, MulticastNetmask, default, 1, added);
            }

            PicoIp4 allHosts = AllMulticastHosts;
            JoinMulticast(&address, &allHosts, 1, PicoSocketConstants.MulticastExclude, null);
#endif

            PicoIp4 network = new() { Address = address.Address & netmask.Address };
            AddRoute(network, netmask, default, 1, added);
            byte* text = stackalloc byte[30];
            ToString(text, added->Address.Address);
            Debug.WriteLine($"Assigned ipv4 {Marshal.PtrToStringAnsi((nint)text)} to device {MarshalName(device)}");
            if (FindDefaultBroadcastRoute()->Link == null)
                FindDefaultBroadcastRoute()->Link = added;
            return 0;
        }
        finally
        {
            if (!inserted && added != null)
            {
#if PICO_SUPPORT_MCAST
                if (added->MulticastGroups != null)
                    GCHandle.FromIntPtr((nint)added->MulticastGroups).Free();
#endif
                NativeMemory.Free(added);
            }
        }
    }

    private static string MarshalName(PicoDevice device)
    {
        int length = Array.IndexOf(device.Name, (byte)0);
        return System.Text.Encoding.ASCII.GetString(device.Name.AsSpan(0, length < 0 ? device.Name.Length : length));
    }

    private int CleanupRoutes(PicoIpv4Link* link)
    {
        foreach (PicoTreeNode node in Routes.TraverseSafe())
        {
            var route = (PicoIpv4Route*)(nint)node.Key!;
            if (link == route->Link)
                DeleteRoute(route->Destination, route->Netmask, unchecked((int)route->Metric));
        }

        return 0;
    }

    internal static void SetBroadcastLink(PicoIpv4Link* link)
    {
        if (link != null)
            FindDefaultBroadcastRoute()->Link = link;
    }

    internal int DeleteLink(PicoDevice? device, PicoIp4 address)
    {
        if (device is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        PicoIpv4Link test = new() { Device = device.Identity, Address = address };
        if (DeviceLinks.FindKey((nint)(&test)) is not nint foundKey)
        {
            setError(PicoError.NoDeviceOrAddress);
            return -1;
        }

        var found = (PicoIpv4Link*)foundKey;
#if PICO_SUPPORT_MCAST
        if (found == _defaultMulticastLink)
        {
            _defaultMulticastLink = null;
            DeleteRoute(MulticastNetwork, MulticastNetmask, 1);
        }

        PicoIp4 allHosts = AllMulticastHosts;
        LeaveMulticast(&address, &allHosts, 1, PicoSocketConstants.MulticastExclude, null);
        PicoTree groups = GetMulticastGroups(found);
        foreach (PicoTreeNode node in groups.TraverseSafe())
        {
            var group = (PicoMulticastGroup)node.Key!;
            ClearMulticastSources(group);
            groups.Delete(group);
        }

        GCHandle.FromIntPtr((nint)found->MulticastGroups).Free();
#endif

        CleanupRoutes(found);
        DeviceLinks.Delete(foundKey);
        if (FindDefaultBroadcastRoute()->Link == found)
            FindDefaultBroadcastRoute()->Link = null;
        NativeMemory.Free(found);
        return 0;
    }

    internal static PicoIpv4Link* GetLink(PicoIp4* address)
    {
        PicoIpv4Link test = new() { Address = *address };
        return DeviceLinks.FindKey((nint)(&test)) is nint found ? (PicoIpv4Link*)found : null;
    }

    internal static PicoIpv4Link* GetLinkByDevice(PicoDevice device)
    {
        foreach (PicoTreeNode node in DeviceLinks.Traverse())
        {
            var link = (PicoIpv4Link*)(nint)node.Key!;
            if (link->Device == device.Identity)
                return link;
        }

        return null;
    }

    internal static PicoIpv4Link* GetNextLinkByDevice(PicoDevice device, PicoIpv4Link* last)
    {
        bool valid = last == null;
        foreach (PicoTreeNode node in DeviceLinks.Traverse())
        {
            var link = (PicoIpv4Link*)(nint)node.Key!;
            if (link->Device == device.Identity)
            {
                if (last == link)
                    valid = true;
                else if (valid)
                    return link;
            }
        }

        return null;
    }

    internal PicoDevice? FindLinkDevice(PicoIp4* address)
    {
        if (address == null)
        {
            setError(PicoError.Invalid);
            return null;
        }

        PicoIpv4Link* link = GetLink(address);
        if (link == null)
        {
            setError(PicoError.NoDeviceOrAddress);
            return null;
        }

        return PicoDevice.FromIdentity(link->Device);
    }

    internal static int IsBroadcast(uint address)
    {
        if (address == PicoConstants.Ipv4Broadcast)
            return 1;

        foreach (PicoTreeNode node in DeviceLinks.Traverse())
        {
            var link = (PicoIpv4Link*)(nint)node.Key!;
            if ((link->Address.Address | ~link->Netmask.Address) == address &&
                link->Netmask.Address != uint.MaxValue)
                return 1;
        }

        return 0;
    }

    internal int CleanupLinks(PicoDevice device)
    {
        foreach (PicoTreeNode node in DeviceLinks.TraverseSafe())
        {
            var link = (PicoIpv4Link*)(nint)node.Key!;
            if (device.Identity == link->Device)
                DeleteLink(device, link->Address);
        }

        return 0;
    }

#if PICO_SUPPORT_MCAST
    private static int CompareMulticastGroups(object left, object right)
    {
        PicoIp4 a = ((PicoMulticastGroup)left).Address.Ipv4;
        PicoIp4 b = ((PicoMulticastGroup)right).Address.Ipv4;
        return Compare(&a, &b);
    }

    private static int CompareMulticastSources(object left, object right) =>
        Compare((PicoIp4*)(nint)left, (PicoIp4*)(nint)right);

    private static PicoTree GetMulticastGroups(PicoIpv4Link* link) =>
        (PicoTree)GCHandle.FromIntPtr((nint)link->MulticastGroups).Target!;

    private static void ClearMulticastSources(PicoMulticastGroup group)
    {
        foreach (PicoTreeNode node in group.Sources.TraverseSafe())
        {
            nint source = (nint)node.Key!;
            group.Sources.Delete(source);
            NativeMemory.Free((void*)source);
        }
    }

    private int UpdateMulticastGroup(PicoMulticastGroup group, PicoTree? filter, byte filterMode)
    {
        ClearMulticastSources(group);
        if (filter is not null)
        {
            foreach (PicoTreeNode node in filter.Traverse())
            {
                if (node.Key is not nint key || key == 0)
                    continue;

                PicoIp4* source;
                try
                {
                    source = (PicoIp4*)NativeMemory.AllocZeroed((nuint)sizeof(PicoIp4));
                }
                catch (OutOfMemoryException)
                {
                    setError(PicoError.OutOfMemory);
                    return -1;
                }

                source->Address = ((PicoIp4*)key)->Address;
                if (group.Sources.Insert((nint)source) is not null)
                {
                    Debug.WriteLine("IPv4: Failed to insert source in tree");
                    setError(_linkError);
                    NativeMemory.Free(source);
                    return -1;
                }
            }
        }

        group.FilterMode = filterMode;
        return 0;
    }
#endif

    internal int JoinMulticast(PicoIp4* multicastLink, PicoIp4* multicastGroup, byte referenceCount,
        byte filterMode, PicoTree? filter)
    {
#if PICO_SUPPORT_MCAST
        PicoIpv4Link* link = multicastLink != null ? GetLink(multicastLink) : null;
        if (link == null)
            link = _defaultMulticastLink;

        PicoTree groups = GetMulticastGroups(link);
        var test = new PicoMulticastGroup { Address = new PicoAddress { Ipv4 = *multicastGroup } };
        var group = (PicoMulticastGroup?)groups.FindKey(test);
        if (group is not null)
        {
            if (referenceCount != 0)
                group.ReferenceCount++;
        }
        else
        {
            try
            {
                group = new PicoMulticastGroup
                {
                    FilterMode = PicoSocketConstants.MulticastInclude,
                    ReferenceCount = 1,
                    Address = test.Address,
                    Sources = new PicoTree(CompareMulticastSources, error => _linkError = (PicoError)error),
                };
            }
            catch (OutOfMemoryException)
            {
                setError(PicoError.OutOfMemory);
                return -1;
            }

            if (groups.Insert(group) is not null)
            {
                Debug.WriteLine("IPv4: Failed to insert group in tree");
                setError(_linkError);
                return -1;
            }
        }

        if (UpdateMulticastGroup(group, filter, filterMode) < 0)
        {
            Debug.WriteLine("Error in mcast_group update");
            return -1;
        }

        return 0;
#else
        return -1;
#endif
    }

    internal int LeaveMulticast(PicoIp4* multicastLink, PicoIp4* multicastGroup, byte referenceCount,
        byte filterMode, PicoTree? filter)
    {
#if PICO_SUPPORT_MCAST
        PicoIpv4Link* link = multicastLink != null ? GetLink(multicastLink) : null;
        if (link == null)
            link = _defaultMulticastLink;
        if (link == null)
            return -1;

        PicoTree groups = GetMulticastGroups(link);
        var test = new PicoMulticastGroup { Address = new PicoAddress { Ipv4 = *multicastGroup } };
        if (groups.FindKey(test) is not PicoMulticastGroup group)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        if (referenceCount != 0 && --group.ReferenceCount < 1)
        {
            ClearMulticastSources(group);
            groups.Delete(group);
        }
        else if (UpdateMulticastGroup(group, filter, filterMode) < 0)
        {
            return -1;
        }

        return 0;
#else
        return -1;
#endif
    }

    internal static PicoIpv4Link* GetDefaultMulticastLink()
    {
#if PICO_SUPPORT_MCAST
        return _defaultMulticastLink;
#else
        return null;
#endif
    }

#if PICO_SUPPORT_MCAST
    private static int FilterMulticast(PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        var test = new PicoMulticastGroup { Address = new PicoAddress { Ipv4 = header->Destination } };
        foreach (PicoTreeNode node in DeviceLinks.Traverse())
        {
            var link = (PicoIpv4Link*)(nint)node.Key!;
            if (GetMulticastGroups(link).FindKey(test) is not PicoMulticastGroup group || frame->Device != link->Device)
                continue;

            switch (group.FilterMode)
            {
                case PicoSocketConstants.MulticastInclude:
                    foreach (PicoTreeNode source in group.Sources.Traverse())
                    {
                        if (header->Source.Address == ((PicoIp4*)(nint)source.Key!)->Address)
                            return 0;
                    }
                    return -1;
                case PicoSocketConstants.MulticastExclude:
                    foreach (PicoTreeNode source in group.Sources.Traverse())
                    {
                        if (header->Source.Address == ((PicoIp4*)(nint)source.Key!)->Address)
                            return -1;
                    }
                    return 0;
                default:
                    return -1;
            }
        }

        return -1;
    }
#endif

    private static int CheckBeforeForward(PicoStack stack, PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        header->TimeToLive = unchecked((byte)(header->TimeToLive - 1));
        if (header->TimeToLive < 1)
        {
            stack.NotifyTtlExpired(frame);
            Debug.WriteLine(" ------------------- TTL EXPIRED");
            return -1;
        }

        header->Checksum = unchecked((ushort)(header->Checksum + 1));
        if (GetLink(&header->Source) != null)
            return -1;
        if (_lastForwardedSource.Address == header->Source.Address && _lastForwardedId == header->Id &&
            _lastForwardedDestination.Address == header->Destination.Address && _lastForwardedProtocol == header->Protocol)
            return -1;

        _lastForwardedSource = header->Source;
        _lastForwardedDestination = header->Destination;
        _lastForwardedId = header->Id;
        _lastForwardedProtocol = header->Protocol;
        return 0;
    }

    private static int CheckForwardDevice(PicoStack stack, PicoFrame* frame)
    {
        if (frame->Length > PicoDevice.FromIdentity(frame->Device).Mtu)
        {
            stack.NotifyPacketTooBig(frame);
            return -1;
        }

        return 0;
    }

    private int Forward(PicoStack stack, PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (header == null)
            return -1;

        PicoIpv4Route* route = FindRoute(&header->Destination);
        if (route == null)
        {
            stack.NotifyDestinationUnreachable(frame);
            return -1;
        }

        frame->Device = route->Link->Device;
        if (CheckBeforeForward(stack, frame) < 0)
            return -1;
        setError(PicoError.ProtocolNotSupported);

        frame->Start = frame->NetworkHeader;
        if (CheckForwardDevice(stack, frame) < 0)
            return -1;

        stack.SendDatalink(frame);
        return 0;
    }

    internal int PushFrame(PicoFrame* frame, PicoIp4* destination, byte protocol)
    {
        byte ttl = PicoIpv4Constants.DefaultTtl;
        byte versionHeaderLength = 0x45;
        if (frame == null || destination == null)
        {
            setError(PicoError.Invalid);
            goto Drop;
        }

        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (header == null)
        {
            Debug.WriteLine("IP header error");
            setError(PicoError.Invalid);
            goto Drop;
        }

        if (destination->Address == 0)
        {
            Debug.WriteLine("IP destination addr error");
            setError(PicoError.Invalid);
            goto Drop;
        }

        PicoIpv4Route* route = FindRoute(destination);
        if (route == null)
        {
            setError(PicoError.HostUnreachable);
            goto Drop;
        }

        PicoIpv4Link* link = route->Link;
        PicoSocket? socket = frame->Socket == null ? null : ((IPicoUdpStack)_protocolStack!).ResolveSocket(frame->Socket);
#if PICO_SUPPORT_MCAST
        if (IsMulticast(destination->Address) != 0)
        {
            switch (protocol)
            {
                case ProtocolUdp:
                    ttl = socket is PicoUdpSocket udp ? udp.MulticastTtl : PicoSocketConstants.DefaultMulticastTtl;
                    break;
#if PICO_SUPPORT_IGMP
                case ProtocolIgmp:
                    versionHeaderLength = 0x46;
                    ttl = 1;
                    byte* options = PicoIpv4Header.Options(header);
                    options[0] = 0x94;
                    options[1] = 0x04;
                    options[2] = 0x00;
                    options[3] = 0x00;
                    if (frame->Device != null && link->Device != frame->Device)
                    {
                        foreach (PicoTreeNode node in DeviceLinks.Traverse())
                        {
                            link = (PicoIpv4Link*)(nint)node.Key!;
                            if (link->Device == frame->Device)
                                break;
                        }
                    }
                    break;
#endif
                default:
                    ttl = PicoIpv4Constants.DefaultTtl;
                    break;
            }
        }
#endif

        header->VersionHeaderLength = versionHeaderLength;
        header->Length = NetworkOrder(unchecked((ushort)(frame->TransportLength + frame->NetworkLength)));
        header->Id = NetworkOrder(_progressiveId);
#if PICO_SUPPORT_IPV4FRAG
        if ((frame->Fragment & PicoIpv4Constants.MoreFragments) == 0)
#endif
            _progressiveId = unchecked((ushort)(_progressiveId + 1));
        if (frame->SendTtl > 0)
            ttl = frame->SendTtl;

        header->Destination = *destination;
        header->Source = frame->LocalIp.Address != 0 ? frame->LocalIp : link->Address;
        header->TimeToLive = ttl;
        header->TypeOfService = frame->SendTos;
        header->Protocol = protocol;
        header->Fragment = NetworkOrder(PicoIpv4Constants.DontFragment);
#if PICO_SUPPORT_IPV4FRAG && PICO_SUPPORT_UDP
        if (protocol == ProtocolUdp)
        {
            if (frame->TransportHeader != frame->Payload)
                header->Length = NetworkOrder(unchecked((ushort)(frame->PayloadLength + PicoUdpHeader.Size + frame->NetworkLength)));
            header->Fragment = NetworkOrder(frame->Fragment);
        }
        if (protocol == ProtocolIcmp4)
            header->Fragment = NetworkOrder(frame->Fragment);
#endif
        Checksum(frame);

        if (socket is not null && socket.Device != null)
        {
            frame->Device = socket.Device;
        }
        else
        {
            frame->Device = link->Device;
            if (socket is not null)
                socket.Device = frame->Device;
        }

#if PICO_SUPPORT_MCAST
        if (IsMulticast(header->Destination.Address) != 0 && protocol != ProtocolIgmp && FilterMulticast(frame) == 0)
        {
            PicoFrame* copy = PicoFrameOperations.Copy(frame);
            if (copy == null)
            {
                setError(PicoError.OutOfMemory);
                goto Drop;
            }

            if (Protocol.Input.Enqueue(copy) <= 0)
                PicoFrameOperations.Discard(copy);
        }
#endif
        int result = GetLink(&header->Destination) != null
            ? Protocol.Input.Enqueue(frame)
            : Protocol.Output.Enqueue(frame);
        if (result > 0)
            return result;

    Drop:
        PicoFrameOperations.Discard(frame);
        return -1;
    }

    private int PushSocketFrame(PicoFrame* frame)
    {
        var endpoint = (PicoRemoteEndpoint*)frame->Info;
        if (frame->Socket == null)
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        PicoSocket socket = ((IPicoUdpStack)_protocolStack!).ResolveSocket(frame->Socket);
        if (endpoint != null)
            return PushFrame(frame, &endpoint->Address.Ipv4, (byte)socket.Protocol!.Number);

        fixed (PicoIp4* destination = &socket.RemoteAddress.Ipv4)
            return PushFrame(frame, destination, (byte)socket.Protocol!.Number);
    }

    private int ReboundLarge(PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV4FRAG
        ushort totalPayloadWritten = 0;
        uint length = frame->TransportLength;
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        PicoIp4 destination = header->Source;
        while (totalPayloadWritten < length)
        {
            uint space = length - totalPayloadWritten;
            if (space > PicoIpv4Constants.MaxPayload)
                space = PicoIpv4Constants.MaxPayload;

            PicoFrame* fragment = Allocate(null, (ushort)space);
            if (fragment == null)
            {
                setError(PicoError.OutOfMemory);
                return -1;
            }

            if (space + totalPayloadWritten < length)
                fragment->Fragment |= PicoIpv4Constants.MoreFragments;
            else
                fragment->Fragment &= PicoIpv4Constants.FragmentMask;
            fragment->Fragment |= (ushort)(totalPayloadWritten >> 3);

            NativeMemory.Copy(frame->TransportHeader + totalPayloadWritten, fragment->TransportHeader, fragment->TransportLength);
            if (PushFrame(fragment, &destination, header->Protocol) > 0)
                totalPayloadWritten = unchecked((ushort)(fragment->TransportLength + totalPayloadWritten));
            else
                break;
        }
        return totalPayloadWritten;
#else
        return -1;
#endif
    }

    internal int Rebound(PicoFrame* frame)
    {
        if (frame == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (header == null)
        {
            setError(PicoError.Invalid);
            return -1;
        }

        PicoIp4 destination = header->Source;
        if (frame->TransportLength > PicoIpv4Constants.MaxPayload)
            return ReboundLarge(frame);
        return PushFrame(frame, &destination, header->Protocol);
    }

    internal void Unreachable(PicoFrame* frame, int error)
    {
#if PICO_SUPPORT_TCP || PICO_SUPPORT_UDP
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        frame->TransportHeader = frame->NetworkHeader + PicoIpv4Constants.HeaderSize;
        _sockets!.TransportError(frame, header->Protocol, error);
#endif
    }

    PicoProtocol IPicoIpv4Protocol.Protocol => Protocol;
    PicoTree IPicoIpv4Protocol.Routes => Routes;
    int IPicoIpv4Protocol.Compare(PicoIp4* left, PicoIp4* right) => Compare(left, right);
    int IPicoIpv4Protocol.ToString(byte* buffer, uint address) => ToString(buffer, address);
    int IPicoIpv4Protocol.FromString(byte* text, uint* address) => FromString(text, address);
    int IPicoIpv4Protocol.IsValidNetmask(uint mask) => IsValidNetmask(mask);
    int IPicoIpv4Protocol.IsUnicast(uint address) => IsUnicast(address);
    int IPicoIpv4Protocol.IsMulticast(uint address) => IsMulticast(address);
    int IPicoIpv4Protocol.IsBroadcast(uint address) => IsBroadcast(address);
    int IPicoIpv4Protocol.IsLoopback(uint address) => IsLoopback(address);
    int IPicoIpv4Protocol.IsValidSource(uint address, PicoDevice device) => IsValidSource(address, device);
    int IPicoIpv4Protocol.AddLink(PicoDevice device, PicoIp4 address, PicoIp4 netmask) => AddLink(device, address, netmask);
    int IPicoIpv4Protocol.DeleteLink(PicoDevice device, PicoIp4 address) => DeleteLink(device, address);
    int IPicoIpv4Protocol.Rebound(PicoFrame* frame) => Rebound(frame);
    int IPicoIpv4Protocol.PushFrame(PicoFrame* frame, PicoIp4* destination, byte protocol) => PushFrame(frame, destination, protocol);
    PicoIpv4Link* IPicoIpv4Protocol.GetLink(PicoIp4* address) => GetLink(address);
    PicoIpv4Link* IPicoIpv4Protocol.GetLinkByDevice(PicoDevice device) => GetLinkByDevice(device);
    PicoIpv4Link* IPicoIpv4Protocol.GetNextLinkByDevice(PicoDevice device, PicoIpv4Link* last) => GetNextLinkByDevice(device, last);
    PicoDevice? IPicoIpv4Protocol.FindLinkDevice(PicoIp4* address) => FindLinkDevice(address);
    PicoIp4* IPicoIpv4Protocol.FindSource(PicoIp4* destination) => FindSource(destination);
    PicoDevice? IPicoIpv4Protocol.FindSourceDevice(PicoIp4* destination) => FindSourceDevice(destination);
    int IPicoIpv4Protocol.AddRoute(PicoIp4 address, PicoIp4 netmask, PicoIp4 gateway, int metric, PicoIpv4Link* link) =>
        AddRoute(address, netmask, gateway, metric, link);
    int IPicoIpv4Protocol.DeleteRoute(PicoIp4 address, PicoIp4 netmask, int metric) => DeleteRoute(address, netmask, metric);
    PicoIp4 IPicoIpv4Protocol.GetRouteGateway(PicoIp4* address) => GetRouteGateway(address);
    void IPicoIpv4Protocol.SetBroadcastLink(PicoIpv4Link* link) => SetBroadcastLink(link);
    void IPicoIpv4Protocol.Unreachable(PicoFrame* frame, int error) => Unreachable(frame, error);
    int IPicoIpv4Protocol.JoinMulticast(PicoIp4* link, PicoIp4* group, byte referenceCount, byte filterMode, PicoTree? filter) =>
        JoinMulticast(link, group, referenceCount, filterMode, filter);
    int IPicoIpv4Protocol.LeaveMulticast(PicoIp4* link, PicoIp4* group, byte referenceCount, byte filterMode, PicoTree? filter) =>
        LeaveMulticast(link, group, referenceCount, filterMode, filter);
    PicoIpv4Link* IPicoIpv4Protocol.GetDefaultMulticastLink() => GetDefaultMulticastLink();
    int IPicoIpv4Protocol.CleanupLinks(PicoDevice device) => CleanupLinks(device);
}
#endif
