using System.Diagnostics;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoAddressing;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoSocketConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_MCAST && PICO_SUPPORT_IPV4
internal sealed unsafe class PicoSocketMulticast(IPicoIpv4Protocol ipv4, Action<PicoError> setError)
#if !PICO_SUPPORT_IPV6
    : IPicoSocketMulticastOperations
#endif
{
    internal readonly PicoTree Sockets = new(CompareSockets, error => setError((PicoError)error));
    internal readonly PicoTree Filter = new(CompareSources, error => setError((PicoError)error));

    private static readonly Func<PicoTree, Membership, sbyte>[,] FilterAggregation =
    {
        { AggregateExcludeExclude, AggregateExcludeInclude },
        { AggregateIncludeExclude, AggregateIncludeInclude },
    };

    private delegate int SetOptionHandler(PicoSocketMulticast multicast, PicoSocket socket, void* value);

    private static readonly SetOptionHandler?[] SetOptionHandlers =
    [
        null,
        static (multicast, socket, value) => multicast.SetUdpTtl(socket, value),
        static (multicast, socket, value) => multicast.SetLoopback(socket, value),
        static (multicast, socket, value) => multicast.AddGroupMembership(socket, value),
        static (multicast, socket, value) => multicast.DropGroupMembership(socket, value),
        static (multicast, socket, value) => multicast.UnblockGroupSource(socket, value),
        static (multicast, socket, value) => multicast.BlockGroupSource(socket, value),
        static (multicast, socket, value) => multicast.AddGroupSourceMembership(socket, value),
        static (multicast, socket, value) => multicast.DropGroupSourceMembership(socket, value),
    ];

    internal sealed class Membership(Action<int> setTreeError)
    {
        internal sbyte FilterMode;
        internal PicoIp4 Link;
        internal PicoIp4 Group;
        internal readonly PicoTree Sources = new(CompareSources, setTreeError);
        internal ushort Protocol;
    }

    private static int CompareLinks(Membership first, Membership second)
    {
        int comparison = first.Protocol.CompareTo(second.Protocol);
        if (comparison != 0)
            return comparison;
        return first.Link.Address.CompareTo(second.Link.Address);
    }

    private static int CompareGroups(Membership first, Membership second)
    {
        int comparison = first.Group.Address.CompareTo(second.Group.Address);
        if (comparison != 0)
            return comparison;
        return CompareLinks(first, second);
    }

    internal static int CompareMemberships(object first, object second)
    {
        var left = (Membership)first;
        var right = (Membership)second;
        int comparison = left.Protocol.CompareTo(right.Protocol);
        if (comparison != 0)
            return comparison;
        return CompareGroups(left, right);
    }

    private static int CompareSockets(object first, object second) =>
        ((nuint)PicoSocketOperations.GetSocketIdentity((PicoSocket)first))
            .CompareTo((nuint)PicoSocketOperations.GetSocketIdentity((PicoSocket)second));

    private static int CompareSources(object first, object second) =>
        ((PicoIp4*)(nint)first)->Address.CompareTo(((PicoIp4*)(nint)second)->Address);

    private Membership? FindMembership(PicoSocket socket, PicoIp4 link, PicoIp4 group)
    {
        var match = new Membership(error => setError((PicoError)error))
        {
            Link = link,
            Group = group,
        };
        if (socket.Network == ipv4.Protocol)
            return socket.MulticastListen?.FindKey(match) as Membership;
        return null;
    }

    private static sbyte AggregateExcludeExclude(PicoTree filter, Membership membership)
    {
        if (!filter.Empty())
        {
            foreach (PicoTreeNode node in filter.TraverseSafe())
            {
                if (membership.Sources.FindKey(node.Key!) is null)
                    filter.Delete(node.Key);
            }
        }
        return MulticastExclude;
    }

    private static sbyte AggregateExcludeInclude(PicoTree filter, Membership membership)
    {
        if (!membership.Sources.Empty())
        {
            foreach (PicoTreeNode node in membership.Sources.TraverseSafe())
            {
                object? source = filter.FindKey(node.Key!);
                if (source is not null)
                    filter.Delete(source);
            }
        }
        return MulticastExclude;
    }

    private static sbyte AggregateIncludeExclude(PicoTree filter, Membership membership)
    {
        if (!membership.Sources.Empty())
        {
            foreach (PicoTreeNode node in filter.TraverseSafe())
            {
                if (membership.Sources.FindKey(node.Key!) is null)
                    filter.Delete(node.Key);
            }
        }

        if (!membership.Sources.Empty())
        {
            foreach (PicoTreeNode node in membership.Sources.TraverseSafe())
            {
                object? source = filter.Insert(node.Key!);
                if (source is not null)
                {
                    if (source == PicoTree.Leaf)
                        return -1;
                    filter.Delete(source);
                }
            }
        }
        return MulticastExclude;
    }

    private static sbyte AggregateIncludeInclude(PicoTree filter, Membership membership)
    {
        if (!membership.Sources.Empty())
        {
            foreach (PicoTreeNode node in membership.Sources.TraverseSafe())
            {
                if (filter.Insert(node.Key!) == PicoTree.Leaf)
                    return -1;
            }
        }
        return MulticastInclude;
    }

    private static int ValidateAggregation(sbyte mode, Membership? membership)
    {
        if (membership is null)
            return -1;
        if (mode > 1 || mode < 0)
            return -1;
        if (membership.FilterMode > 1)
            return -1;
        return 0;
    }

    internal int AggregateFilters(PicoIp4 link, PicoIp4 group)
    {
        sbyte mode = MulticastInclude;
        if (!Filter.Empty())
        {
            foreach (PicoTreeNode node in Filter.TraverseSafe())
                Filter.Delete(node.Key);
        }

        foreach (PicoTreeNode node in Sockets.TraverseSafe())
        {
            var socket = (PicoSocket)node.Key!;
            Membership? membership = FindMembership(socket, link, group);
            if (membership is not null)
            {
                if (ValidateAggregation(mode, membership) < 0)
                {
                    setError(PicoError.Invalid);
                    return -1;
                }

                mode = FilterAggregation[mode, membership.FilterMode](Filter, membership);
                if (mode > 1 || mode < 0)
                    return -1;
            }
        }
        return mode;
    }

    private static int FilterInclude(Membership membership, PicoIp4 source)
    {
        if (!membership.Sources.Empty())
        {
            foreach (PicoTreeNode node in membership.Sources.Traverse())
            {
                if (source.Address == ((PicoIp4*)(nint)node.Key!)->Address)
                {
                    Log($"MCAST: IP {source.Address:X8} in included socket source list");
                    return 0;
                }
            }
        }
        Log($"MCAST: IP {source.Address:X8} NOT in included socket source list");
        return -1;
    }

    private static int FilterExclude(Membership membership, PicoIp4 source)
    {
        if (!membership.Sources.Empty())
        {
            foreach (PicoTreeNode node in membership.Sources.Traverse())
            {
                if (source.Address == ((PicoIp4*)(nint)node.Key!)->Address)
                {
                    Log($"MCAST: IP {source.Address:X8} in excluded socket source list");
                    return -1;
                }
            }
        }
        Log($"MCAST: IP {source.Address:X8} NOT in excluded socket source list");
        return 0;
    }

    internal static int FilterSource(Membership membership, PicoIp4 source)
    {
        if (membership.FilterMode == MulticastInclude)
            return FilterInclude(membership, source);
        if (membership.FilterMode == MulticastExclude)
            return FilterExclude(membership, source);
        return -1;
    }

    private PicoIpv4Link* FindFilterLink(PicoSocket socket)
    {
        if (socket.MulticastListen is null)
            return null;
        if (socket.Network == ipv4.Protocol)
        {
            PicoIp4 local = socket.LocalAddress.Ipv4;
            if (local.Address == 0)
                return ipv4.GetDefaultMulticastLink();
            return ipv4.GetLink(&local);
        }
        return null;
    }

    public int FilterIpv4(PicoSocket socket, PicoIp4* group, PicoIp4* source)
    {
        PicoIpv4Link* link = FindFilterLink(socket);
        if (link == null)
            return -1;
        Membership? membership = FindMembership(socket, link->Address, *group);
        if (membership is null)
            return -1;
        return FilterSource(membership, *source);
    }

    public void* FindIpv4LinkDevice(PicoIp4* address)
    {
        PicoDevice? device = ipv4.FindLinkDevice(address);
        return device is null ? null : device.Identity;
    }

    private PicoIpv4Link* GetMulticastLink(PicoAddress* address)
    {
        if (address->Ipv4.Address == 0)
            return ipv4.GetDefaultMulticastLink();
        return ipv4.GetLink(&address->Ipv4);
    }

    private static int PreValidateRequest(PicoIpMulticastRequest* request)
    {
        if (request == null)
            return -1;
        if (request->GroupAddress.Ipv4.Address == 0)
            return -1;
        return 0;
    }

    private PicoIpv4Link* ValidateRequest(PicoIpMulticastRequest* request)
    {
        if (PreValidateRequest(request) < 0)
            return null;
        if (ipv4.IsUnicast(request->GroupAddress.Ipv4.Address) != 0)
            return null;
        return GetMulticastLink(&request->LinkAddress);
    }

    private static int PreValidateSourceRequest(PicoIpMulticastSourceRequest* request)
    {
        if (request == null)
            return -1;
        if (request->GroupAddress.Ipv4.Address == 0)
            return -1;
        return 0;
    }

    private PicoIpv4Link* ValidateSourceRequest(PicoIpMulticastSourceRequest* request)
    {
        if (PreValidateSourceRequest(request) < 0)
            return null;
        if (ipv4.IsUnicast(request->GroupAddress.Ipv4.Address) != 0)
            return null;
        if (ipv4.IsUnicast(request->SourceAddress.Ipv4.Address) == 0)
            return null;
        return GetMulticastLink(&request->LinkAddress);
    }

    internal PicoIpv4Link* FindRequestLink(void* value, bool bySource)
    {
        PicoIpv4Link* link;
        if (!bySource)
        {
            var request = (PicoIpMulticastRequest*)value;
            link = ValidateRequest(request);
            if (link == null)
                return null;
            if (request->LinkAddress.Ipv4.Address == 0)
                request->LinkAddress.Ipv4.Address = link->Address.Address;
        }
        else
        {
            var request = (PicoIpMulticastSourceRequest*)value;
            if (request == null)
                return null;
            link = ValidateSourceRequest(request);
            if (link == null)
                return null;
            if (request->LinkAddress.Ipv4.Address == 0)
                request->LinkAddress.Ipv4 = link->Address;
        }
        return link;
    }

    public int GetOption(PicoSocket socket, int option, void* value)
    {
        switch (option)
        {
            case MulticastInterface:
                setError(PicoError.OperationNotSupported);
                return -1;
            case MulticastTtl:
                if (socket.Protocol?.Number == ProtocolUdp)
                    GetUdpTtl(socket, (byte*)value);
                else
                {
                    *(byte*)value = 0;
                    setError(PicoError.Invalid);
                    return -1;
                }
                break;
            case MulticastLoop:
                if (socket.Protocol?.Number == ProtocolUdp)
                    *(byte*)value = socket.HasOption(OptionMulticastLoop) ? (byte)1 : (byte)0;
                else
                {
                    *(byte*)value = 0;
                    setError(PicoError.Invalid);
                    return -1;
                }
                break;
            default:
                setError(PicoError.Invalid);
                return -1;
        }
        return 0;
    }

    public int SetOption(PicoSocket? socket, int option, void* value)
    {
        int index = option - MulticastInterface;
        if (option < MulticastInterface || option > DropSourceMembership)
        {
            setError(PicoError.OperationNotSupported);
            return -1;
        }
        if (CheckSocket(socket) < 0)
            return -1;
        SetOptionHandler? handler = SetOptionHandlers[index];
        if (handler is null)
        {
            setError(PicoError.OperationNotSupported);
            return -1;
        }
        return handler(this, socket!, value);
    }

    private int CheckSocket(PicoSocket? socket)
    {
        setError(PicoError.Invalid);
        if (socket is null)
            return -1;
        if (socket.Protocol is null)
            return -1;
        if (socket.Protocol.Number != ProtocolUdp)
            return -1;
        setError(PicoError.NoError);
        return 0;
    }

    private int SetUdpTtl(PicoSocket? socket, void* value)
    {
        byte ttl = *(byte*)value;
        if (socket is null)
        {
            setError(PicoError.Invalid);
            return -1;
        }
        ((PicoUdpSocket)socket).MulticastTtl = ttl;
        return 0;
    }

    private static int GetUdpTtl(PicoSocket? socket, byte* value)
    {
        if (socket is null)
            return -1;
        *value = ((PicoUdpSocket)socket).MulticastTtl;
        return 0;
    }

    private int SetLoopback(PicoSocket socket, void* value)
    {
        byte enabled = *(byte*)value;
        if (enabled == 0)
        {
            socket.DisableOption(OptionMulticastLoop);
            return 0;
        }
        else if (enabled == 1)
        {
            socket.EnableOption(OptionMulticastLoop);
            return 0;
        }
        setError(PicoError.Invalid);
        return -1;
    }

    internal void DeleteMemberships(PicoSocket socket)
    {
        PicoTree? listenTree = socket.Network == ipv4.Protocol ? socket.MulticastListen : null;
        if (listenTree is not null)
        {
            Sockets.Delete(socket);
            foreach (PicoTreeNode node in listenTree.TraverseSafe())
            {
                var listen = (Membership)node.Key!;
                int mode;
                try
                {
                    mode = AggregateFilters(listen.Link, listen.Group);
                }
                finally
                {
                    foreach (PicoTreeNode sourceNode in listen.Sources.TraverseSafe())
                    {
                        nint source = (nint)sourceNode.Key!;
                        listen.Sources.Delete(source);
                        NativeMemory.Free((void*)source);
                    }
                }

                if (mode >= 0 && socket.Network == ipv4.Protocol)
                {
                    PicoIp4 link = listen.Link;
                    PicoIp4 group = listen.Group;
                    ipv4.LeaveMulticast(&link, &group, 1, (byte)mode, Filter);
                }
                listenTree.Delete(listen);
            }
            socket.MulticastListen = null;
        }
    }

    private int VerifyListenTree(PicoSocket socket, bool allocate)
    {
        if (!allocate)
            return -1;
        if (socket.Network == ipv4.Protocol)
        {
            try
            {
                socket.MulticastListen = new PicoTree(CompareMemberships, error => setError((PicoError)error));
            }
            catch (OutOfMemoryException)
            {
                setError(PicoError.OutOfMemory);
                return -1;
            }
            return 0;
        }
        return -1;
    }

    private PicoIpv4Link* CheckRequest(PicoSocket socket, void* value, bool allocate, bool bySource)
    {
        PicoTree? listenTree = socket.Network == ipv4.Protocol ? socket.MulticastListen : null;
        if (value == null)
        {
            setError(PicoError.Invalid);
            return null;
        }

        PicoIpv4Link* link = socket.Network == ipv4.Protocol ? FindRequestLink(value, bySource) : null;
        if (link == null)
        {
            setError(PicoError.Invalid);
            return null;
        }

        if (listenTree is null)
        {
            if (VerifyListenTree(socket, allocate) < 0)
                return null;
        }
        return link;
    }

    private struct RequestParameters
    {
        internal PicoIpMulticastRequest* Request;
        internal PicoIpMulticastSourceRequest* SourceRequest;
        internal PicoIpv4Link* Link;
        internal PicoIp4* Address;
        internal Membership? Listen;
    }

    private int GetRequestParameters(ref RequestParameters parameters, PicoSocket socket, void* value, bool allocate, bool bySource)
    {
        if (bySource)
            parameters.SourceRequest = (PicoIpMulticastSourceRequest*)value;
        else
            parameters.Request = (PicoIpMulticastRequest*)value;

        parameters.Link = CheckRequest(socket, value, allocate, bySource);
        if (parameters.Link == null)
            return -1;

        parameters.Address = &parameters.Link->Address;
        if (bySource)
            parameters.Listen = FindMembership(socket, parameters.SourceRequest->LinkAddress.Ipv4, parameters.SourceRequest->GroupAddress.Ipv4);
        else
            parameters.Listen = FindMembership(socket, parameters.Request->LinkAddress.Ipv4, parameters.Request->GroupAddress.Ipv4);
        return 0;
    }

    internal int AddGroupMembership(PicoSocket socket, void* value)
    {
        RequestParameters parameters = default;
        if (GetRequestParameters(ref parameters, socket, value, true, false) < 0)
            return -1;

        if (parameters.Listen is not null)
        {
            if (parameters.Listen.FilterMode != MulticastExclude)
                Log("pico_socket_setoption: ERROR any-source multicast (exclude) on source-specific multicast (include)");
            else
                Log("pico_socket_setoption: ERROR duplicate PICO_IP_ADD_MEMBERSHIP");
            setError(PicoError.Invalid);
            return -1;
        }

        try
        {
            parameters.Listen = new Membership(error => setError((PicoError)error))
            {
                FilterMode = MulticastExclude,
                Link = parameters.Request->LinkAddress.Ipv4,
                Group = parameters.Request->GroupAddress.Ipv4,
                Protocol = socket.Network!.Number,
            };
        }
        catch (OutOfMemoryException)
        {
            setError(PicoError.OutOfMemory);
            return -1;
        }

        PicoTree listenTree = socket.MulticastListen!;
        if (listenTree.Insert(parameters.Listen) is not null)
            return -1;
        if (Sockets.Insert(socket) == PicoTree.Leaf)
        {
            listenTree.Delete(parameters.Listen);
            return -1;
        }

        int mode = AggregateFilters(*parameters.Address, parameters.Request->GroupAddress.Ipv4);
        if (mode < 0)
            return -1;

        Log("PICO_IP_ADD_MEMBERSHIP - success");
        if (socket.Network == ipv4.Protocol)
            return ipv4.JoinMulticast(&parameters.Request->LinkAddress.Ipv4, &parameters.Request->GroupAddress.Ipv4, 1, (byte)mode, Filter);
        return -1;
    }

    internal int DropGroupMembership(PicoSocket socket, void* value)
    {
        RequestParameters parameters = default;
        if (GetRequestParameters(ref parameters, socket, value, false, false) < 0)
            return -1;

        if (parameters.Listen is null)
        {
            Log("pico_socket_setoption: ERROR PICO_IP_DROP_MEMBERSHIP before PICO_IP_ADD_MEMBERSHIP/SOURCE_MEMBERSHIP");
            setError(PicoError.AddressNotAvailable);
            return -1;
        }

        PicoTree listenTree = socket.MulticastListen!;
        PicoTree sources = parameters.Listen.Sources;
        listenTree.Delete(parameters.Listen);
        if (listenTree.Empty())
        {
            socket.MulticastListen = null;
            Sockets.Delete(socket);
        }

        int mode;
        try
        {
            mode = AggregateFilters(*parameters.Address, parameters.Request->GroupAddress.Ipv4);
        }
        finally
        {
            foreach (PicoTreeNode node in sources.TraverseSafe())
            {
                nint source = (nint)node.Key!;
                sources.Delete(source);
                NativeMemory.Free((void*)source);
            }
        }
        if (mode < 0)
            return -1;
        if (socket.Network == ipv4.Protocol)
            return ipv4.LeaveMulticast(&parameters.Request->LinkAddress.Ipv4, &parameters.Request->GroupAddress.Ipv4, 1, (byte)mode, Filter);
        return -1;
    }

    internal int UnblockGroupSource(PicoSocket socket, void* value)
    {
        RequestParameters parameters = default;
        if (GetRequestParameters(ref parameters, socket, value, false, true) < 0)
            return -1;

        if (parameters.Listen is null)
        {
            Log("pico_socket_setoption: ERROR PICO_IP_UNBLOCK_SOURCE before PICO_IP_ADD_MEMBERSHIP");
            setError(PicoError.Invalid);
            return -1;
        }

        if (parameters.Listen.FilterMode != MulticastExclude)
        {
            Log("pico_socket_setoption: ERROR any-source multicast (exclude) on source-specific multicast (include)");
            setError(PicoError.Invalid);
            return -1;
        }

        PicoAddress candidate = parameters.SourceRequest->SourceAddress;
        PicoTree tree = parameters.Listen.Sources;
        object? source = tree.FindKey((nint)(&candidate));
        if (source is null)
        {
            Log("pico_socket_setoption: ERROR address to unblock not in source list");
            setError(PicoError.AddressNotAvailable);
            return -1;
        }

        tree.Delete(source);
        int mode;
        try
        {
            mode = AggregateFilters(*parameters.Address, parameters.SourceRequest->GroupAddress.Ipv4);
        }
        finally
        {
            NativeMemory.Free((void*)(nint)source);
        }
        if (mode < 0)
            return -1;
        if (socket.Network == ipv4.Protocol)
            return ipv4.LeaveMulticast(&parameters.SourceRequest->LinkAddress.Ipv4, &parameters.SourceRequest->GroupAddress.Ipv4, 0, (byte)mode, Filter);
        return -1;
    }

    internal int BlockGroupSource(PicoSocket socket, void* value)
    {
        RequestParameters parameters = default;
        if (GetRequestParameters(ref parameters, socket, value, false, true) < 0)
            return -1;

        if (parameters.Listen is null)
        {
            Log("pico_socket_setoption: ERROR PICO_IP_BLOCK_SOURCE before PICO_IP_ADD_MEMBERSHIP");
            setError(PicoError.Invalid);
            return -1;
        }

        if (parameters.Listen.FilterMode != MulticastExclude)
        {
            Log("pico_socket_setoption: ERROR any-source multicast (exclude) on source-specific multicast (include)");
            setError(PicoError.Invalid);
            return -1;
        }

        PicoAddress candidate = parameters.SourceRequest->SourceAddress;
        PicoTree tree = parameters.Listen.Sources;
        if (tree.FindKey((nint)(&candidate)) is not null)
        {
            Log("pico_socket_setoption: ERROR address to block already in source list");
            setError(PicoError.OutOfMemory);
            return -1;
        }
        if (InsertSource(tree, candidate) == null)
            return -1;

        int mode = AggregateFilters(*parameters.Address, parameters.SourceRequest->GroupAddress.Ipv4);
        if (mode < 0)
            return -1;
        if (socket.Network == ipv4.Protocol)
            return ipv4.JoinMulticast(&parameters.SourceRequest->LinkAddress.Ipv4, &parameters.SourceRequest->GroupAddress.Ipv4, 0, (byte)mode, Filter);
        return -1;
    }

    internal int AddGroupSourceMembership(PicoSocket socket, void* value)
    {
        byte referenceCount = 0;
        RequestParameters parameters = default;
        if (GetRequestParameters(ref parameters, socket, value, true, true) < 0)
            return -1;

        PicoTree listenTree = socket.MulticastListen!;
        if (parameters.Listen is not null)
        {
            PicoTree tree = parameters.Listen.Sources;
            if (parameters.Listen.FilterMode != MulticastInclude)
            {
                Log("pico_socket_setoption: ERROR source-specific multicast (include) on any-source multicast (exclude)");
                setError(PicoError.Invalid);
                return -1;
            }

            PicoAddress candidate = parameters.SourceRequest->SourceAddress;
            if (tree.FindKey((nint)(&candidate)) is not null)
            {
                Log("pico_socket_setoption: ERROR source address to allow already in source list");
                setError(PicoError.AddressNotAvailable);
                return -1;
            }
            if (InsertSource(tree, candidate) == null)
                return -1;
        }
        else
        {
            try
            {
                parameters.Listen = new Membership(error => setError((PicoError)error))
                {
                    FilterMode = MulticastInclude,
                    Link = parameters.SourceRequest->LinkAddress.Ipv4,
                    Group = parameters.SourceRequest->GroupAddress.Ipv4,
                };
            }
            catch (OutOfMemoryException)
            {
                setError(PicoError.OutOfMemory);
                return -1;
            }

            PicoTree tree = parameters.Listen.Sources;
            PicoAddress* source = InsertSource(tree, parameters.SourceRequest->SourceAddress);
            if (source == null)
                return -1;
            if (listenTree.Insert(parameters.Listen) is not null)
            {
                tree.Delete((nint)source);
                NativeMemory.Free(source);
                return -1;
            }
            referenceCount = 1;
        }

        if (Sockets.Insert(socket) == PicoTree.Leaf)
            return -1;
        int mode = AggregateFilters(*parameters.Address, parameters.SourceRequest->GroupAddress.Ipv4);
        if (mode < 0)
            return -1;
        if (socket.Network == ipv4.Protocol)
            return ipv4.JoinMulticast(&parameters.SourceRequest->LinkAddress.Ipv4, &parameters.SourceRequest->GroupAddress.Ipv4, referenceCount, (byte)mode, Filter);
        return -1;
    }

    internal int DropGroupSourceMembership(PicoSocket socket, void* value)
    {
        byte referenceCount = 0;
        RequestParameters parameters = default;
        if (GetRequestParameters(ref parameters, socket, value, false, true) < 0)
            return -1;

        PicoTree listenTree = socket.MulticastListen!;
        if (parameters.Listen is null)
        {
            Log("pico_socket_setoption: ERROR PICO_IP_DROP_SOURCE_MEMBERSHIP before PICO_IP_ADD_SOURCE_MEMBERSHIP");
            setError(PicoError.AddressNotAvailable);
            return -1;
        }
        if (parameters.Listen.FilterMode != MulticastInclude)
        {
            Log("pico_socket_setoption: ERROR source-specific multicast (include) on any-source multicast (exclude)");
            setError(PicoError.Invalid);
            return -1;
        }

        PicoTree tree = parameters.Listen.Sources;
        PicoAddress candidate = parameters.SourceRequest->SourceAddress;
        object? source = tree.FindKey((nint)(&candidate));
        if (source is null)
        {
            Log("pico_socket_setoption: ERROR address to drop not in source list");
            setError(PicoError.AddressNotAvailable);
            return -1;
        }

        tree.Delete(source);
        if (tree.Empty())
        {
            referenceCount = 1;
            listenTree.Delete(parameters.Listen);
            if (listenTree.Empty())
            {
                socket.MulticastListen = null;
                Sockets.Delete(socket);
            }
        }

        int mode;
        try
        {
            mode = AggregateFilters(*parameters.Address, parameters.SourceRequest->GroupAddress.Ipv4);
        }
        finally
        {
            NativeMemory.Free((void*)(nint)source);
        }
        if (mode < 0)
            return -1;
        if (socket.Network == ipv4.Protocol)
            return ipv4.LeaveMulticast(&parameters.SourceRequest->LinkAddress.Ipv4, &parameters.SourceRequest->GroupAddress.Ipv4, referenceCount, (byte)mode, Filter);
        return -1;
    }

    private PicoAddress* InsertSource(PicoTree tree, PicoAddress address)
    {
        PicoAddress* source;
        try
        {
            source = (PicoAddress*)NativeMemory.AllocZeroed((nuint)sizeof(PicoAddress));
        }
        catch (OutOfMemoryException)
        {
            setError(PicoError.OutOfMemory);
            return null;
        }

        *source = address;
        if (tree.Insert((nint)source) is not null)
        {
            NativeMemory.Free(source);
            return null;
        }
        return source;
    }

    [Conditional("PICO_DEBUG_MCAST")]
    private static void Log(string message) => Trace.WriteLine(message);
}
#endif
