using System.Buffers.Binary;
using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.PicoTcp.PicoAddressing;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoFragments(PicoStack stack, Action<PicoError> setError)
{
#if (PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG) || (PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG)
    private sealed class FragmentState(Comparison<object> compare)
    {
        internal readonly PicoTree Frames = new(compare, error => _treeError = (PicoError)error);
        internal uint Identifier;
        internal uint Timer;
    }

    private static PicoError _treeError;
#endif

#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
    private const ulong Ipv4Timeout = 15000;
    private static readonly FragmentState Ipv4 = new((left, right) =>
        Ipv4Offset(((PicoFrame*)(nint)left)->Fragment).CompareTo(Ipv4Offset(((PicoFrame*)(nint)right)->Fragment)));

    private static uint Ipv4Offset(ushort fragment) => (uint)(fragment & PicoIpv4Constants.FragmentMask) << 3;

    private static int Ipv4Match(PicoFrame* left, PicoFrame* right)
    {
        if (left == null || right == null)
            return -1;

        var a = (PicoIpv4Header*)left->NetworkHeader;
        var b = (PicoIpv4Header*)right->NetworkHeader;
        if (a == null || b == null)
            return -2;
        if (a->Source.Address != b->Source.Address)
            return 1;
        if (a->Destination.Address != b->Destination.Address)
            return 2;

        return 0;
    }
#endif

#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
    private const ulong Ipv6Timeout = 60000;
    private const int Ipv6HeaderLength = 40;
    private const int Ipv6SourceOffset = 8;
    private const int Ipv6DestinationOffset = 24;
    private const int Ipv6IdentifierOffset = 4;
    private static readonly FragmentState Ipv6 = new((left, right) =>
        Ipv6Offset(((PicoFrame*)(nint)left)->Fragment).CompareTo(Ipv6Offset(((PicoFrame*)(nint)right)->Fragment)));

    private static uint Ipv6Offset(ushort fragment) => (uint)(fragment & 0xfff8);

    private static int Ipv6Match(PicoFrame* left, PicoFrame* right)
    {
        if (left == null || right == null)
            return -1;

        byte* a = left->NetworkHeader;
        byte* b = right->NetworkHeader;
        if (a == null || b == null)
            return -2;
        if (!Ipv6Address(a + Ipv6SourceOffset).SequenceEqual(Ipv6Address(b + Ipv6SourceOffset)))
            return 1;
        if (!Ipv6Address(a + Ipv6DestinationOffset).SequenceEqual(Ipv6Address(b + Ipv6DestinationOffset)))
            return 2;

        return 0;
    }

    private static ReadOnlySpan<byte> Ipv6Address(byte* address) => new(address, PicoConstants.Ipv6Size);
#endif

#if (PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG) || (PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG)
    private void Complete(uint length, byte protocol, byte network)
    {
#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        if (network == ProtocolIpv4)
        {
            if (Reassemble(Ipv4.Frames, length, protocol, network) == 0)
            {
                stack.CancelTimer(Ipv4.Timer);
                Ipv4.Timer = 0;
            }

            return;
        }
#endif
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        if (network == ProtocolIpv6 && Reassemble(Ipv6.Frames, length, protocol, network) == 0)
        {
            stack.CancelTimer(Ipv6.Timer);
            Ipv6.Timer = 0;
        }
#endif
    }

    private static void EmptyTree(PicoTree? tree)
    {
        if (tree is null)
            return;

        foreach (PicoTreeNode node in tree.TraverseSafe())
        {
            nint item = (nint)node.Key!;
            tree.Delete(item);
            PicoFrameOperations.Discard((PicoFrame*)item);
        }
    }

    private int CheckComplete(PicoTree? tree, byte protocol, byte network)
    {
        if (tree is null)
            return 0;

        uint offset = 0;
        foreach (PicoTreeNode node in tree.TraverseSafe())
        {
            var frame = (PicoFrame*)(nint)node.Key!;
            if (frame == null)
                continue;
            if (GetOffset(frame, network) != offset)
                return -1;

            offset += frame->TransportLength;
            if (!HasMore(frame, network))
            {
                Complete(offset, protocol, network);
                return 0;
            }
        }

        return 1;
    }

    private void Expire(PicoTree? tree)
    {
        if (tree is null)
        {
            Log("Expired packet but no tree supplied!");
            return;
        }

        PicoFrame* first = First(tree);
        if (first == null)
        {
            Log("Empty tree - not sending notify");
            return;
        }

        SendExpiryNotification(first);
        EmptyTree(tree);
    }

    private void SendExpiryNotification(PicoFrame* first)
    {
        if (first == null)
            return;

        byte network = 0;
#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        if (PicoProtocol.IsIpv4(first))
        {
            network = ProtocolIpv4;
            Log($"Packet expired! ID:{Ipv4.Identifier}");
        }
#endif
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        if (PicoProtocol.IsIpv6(first))
        {
            network = ProtocolIpv6;
            Log($"Packet expired! ID:{Ipv6.Identifier}");
        }
#endif
        if (GetOffset(first, network) == 0 && stack.DestinationIsUnicast(first))
        {
            Log("sending notify");
            stack.NotifyFragmentExpired(first);
        }
        else
        {
            Log("Not first packet or not unicast address, not sending notify");
        }
    }

    private uint StartTimer(PicoTree tree, ulong timeout) => stack.AddTimer(timeout, (_, _) => Expire(tree), 0);

    private static PicoFrame* First(PicoTree tree) => tree.First() is nint first ? (PicoFrame*)first : null;

    private bool Insert(PicoTree tree, PicoFrame* frame)
    {
        if (tree.Insert((nint)frame) is null)
            return true;

        setError(_treeError);
        Log("FRAG: Could not insert picoframe in tree");
        PicoFrameOperations.Discard(frame);
        return false;
    }

    private int Reassemble(PicoTree? tree, uint length, byte protocol, byte network)
    {
        if (tree is null)
        {
            Log("Cannot reassemble packet, no tree supplied!");
            return -1;
        }

        PicoFrame* first = First(tree);
        if (first == null)
        {
            Log("Cannot reassemble packet, empty tree supplied!");
            return -2;
        }

        ushort headerLength = GetHeaderLength(network);
        if (headerLength == 0)
            return -3;
        if (length > ushort.MaxValue - headerLength)
            return 1;

        uint queuedLength = 0;
        foreach (PicoTreeNode node in tree.Traverse())
        {
            var frame = (PicoFrame*)(nint)node.Key!;
            queuedLength += frame->TransportLength;
            if (queuedLength > length)
                return 1;
        }

        PicoFrame* full = PicoFrameOperations.Allocate(headerLength + length);
        if (full == null)
            return 1;

        full->NetworkHeader = full->Buffer;
        full->NetworkLength = headerLength;
        new ReadOnlySpan<byte>(first->NetworkHeader, headerLength)
            .CopyTo(new Span<byte>(full->NetworkHeader, headerLength));
        full->TransportHeader = full->NetworkHeader + headerLength;
        full->TransportLength = (ushort)length;
        full->Device = first->Device;
        uint offset = 0;
        foreach (PicoTreeNode node in tree.TraverseSafe())
        {
            nint item = (nint)node.Key!;
            var frame = (PicoFrame*)item;
            new ReadOnlySpan<byte>(frame->TransportHeader, frame->TransportLength)
                .CopyTo(new Span<byte>(full->TransportHeader + offset, frame->TransportLength));
            offset += frame->TransportLength;
            tree.Delete(item);
            PicoFrameOperations.Discard(frame);
        }

        if (stack.ReceiveTransport(full, protocol, out bool discarded) == -1 && !discarded)
            PicoFrameOperations.Discard(full);
        return 0;
    }

    private static ushort GetHeaderLength(byte network)
    {
#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        if (network == ProtocolIpv4)
            return (ushort)sizeof(PicoIpv4Header);
#endif
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        if (network == ProtocolIpv6)
            return Ipv6HeaderLength;
#endif

        return 0;
    }

    private static bool HasMore(PicoFrame* frame, byte network)
    {
        if (frame == null)
        {
            Log("no frame given to determine more flag");
            return false;
        }

#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        if (network == ProtocolIpv4)
            return (frame->Fragment & PicoIpv4Constants.MoreFragments) != 0;
#endif
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        if (network == ProtocolIpv6)
            return (frame->Fragment & 1) != 0;
#endif

        return false;
    }

    private static uint GetOffset(PicoFrame* frame, byte network)
    {
        if (frame == null)
        {
            Log("no frame given to determine offset");
            return 0;
        }

#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        if (network == ProtocolIpv4)
            return Ipv4Offset(frame->Fragment);
#endif
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        if (network == ProtocolIpv6)
            return Ipv6Offset(frame->Fragment);
#endif

        return 0;
    }
#endif

    internal partial void ProcessIpv6(byte* fragmentHeader, PicoFrame* frame, byte protocol)
    {
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        if (frame == null || fragmentHeader == null)
        {
            Log("Bad arguments provided to pico_ipv6_process_frag");
            return;
        }

        uint identifier = BinaryPrimitives.ReadUInt32BigEndian(new ReadOnlySpan<byte>(fragmentHeader + Ipv6IdentifierOffset, 4));
        PicoFrame* first = First(Ipv6.Frames);
        if (first != null)
        {
            if (Ipv6Match(frame, first) == 0 && identifier == Ipv6.Identifier)
            {
                PicoFrame* copy = PicoFrameOperations.Copy(frame);
                if (copy == null)
                {
                    Log($"Could not allocate memory to continue reassembly of IPV6 fragmented packet (id: {Ipv6.Identifier})");
                    return;
                }

                if (!Insert(Ipv6.Frames, copy))
                    return;
            }
        }
        else
        {
            if (Ipv6.Identifier != 0 && identifier == Ipv6.Identifier)
            {
                Log($"discarded late arrival, exp:{Ipv6.Identifier} found:{identifier}");
                return;
            }

            PicoFrame* copy = PicoFrameOperations.Copy(frame);
            if (copy == null)
            {
                Log("Could not allocate memory to start reassembly of fragmented packet");
                return;
            }

            Ipv6.Timer = StartTimer(Ipv6.Frames, Ipv6Timeout);
            if (Ipv6.Timer == 0)
            {
                Log("FRAG: Failed to start IPv6 expiration timer");
                EmptyTree(Ipv6.Frames);
            }

            Ipv6.Identifier = identifier;
            Log($"Started new reassembly, ID:{identifier}");
            if (!Insert(Ipv6.Frames, copy))
                return;
        }

        CheckComplete(Ipv6.Frames, protocol, ProtocolIpv6);
#endif
    }

    internal partial void ProcessIpv4(PicoIpv4Header* header, PicoFrame* frame, byte protocol)
    {
#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        if (frame == null || header == null)
        {
            Log("Bad arguments provided to pico_ipv4_process_frag");
            return;
        }

        uint identifier = header->Id;
        PicoFrame* first = First(Ipv4.Frames);
        if (first != null)
        {
            if (identifier != Ipv4.Identifier && Ipv4Offset(frame->Fragment) == 0)
            {
                EmptyTree(Ipv4.Frames);
                first = null;
                Ipv4.Identifier = 0;
            }

            if (Ipv4Match(frame, first) == 0 && identifier == Ipv4.Identifier)
            {
                PicoFrame* copy = PicoFrameOperations.Copy(frame);
                if (copy == null)
                {
                    Log($"Could not allocate memory to continue reassembly of IPV4 fragmented packet (id: {Ipv4.Identifier})");
                    return;
                }

                if (!Insert(Ipv4.Frames, copy))
                    return;
            }
        }
        else
        {
            if (Ipv4.Identifier != 0 && identifier == Ipv4.Identifier)
                return;

            PicoFrame* copy = PicoFrameOperations.Copy(frame);
            if (copy == null)
            {
                Log("Could not allocate memory to start reassembly fragmented packet");
                return;
            }

            Ipv4.Timer = StartTimer(Ipv4.Frames, Ipv4Timeout);
            if (Ipv4.Timer == 0)
            {
                Log("FRAG: Failed to start IPv4 expiration timer");
                EmptyTree(Ipv4.Frames);
            }

            Ipv4.Identifier = identifier;
            Log($"Started new reassembly, ID:{identifier}");
            if (!Insert(Ipv4.Frames, copy))
                return;
        }

        CheckComplete(Ipv4.Frames, protocol, ProtocolIpv4);
#endif
    }

    internal partial void Deinitialize()
    {
#if PICO_SUPPORT_IPV4 && PICO_SUPPORT_IPV4FRAG
        EmptyTree(Ipv4.Frames);
#endif
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_IPV6FRAG
        EmptyTree(Ipv6.Frames);
#endif
    }

    [Conditional("DEBUG_FRAG")]
    private static void Log(string message) => Debug.WriteLine(message);
}
