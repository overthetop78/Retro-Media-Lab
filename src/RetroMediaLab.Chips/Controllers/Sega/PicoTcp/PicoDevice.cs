using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoDeviceRegistry
{
    private const uint DefaultMtu = 1500;
    private const int MinimumLoopScore = 16;
    private PicoTreeNode? _inputNode;
    private PicoTreeNode? _outputNode;
    private readonly IPicoDeviceStack _stack;

    internal PicoDeviceRegistry(IPicoDeviceStack stack)
    {
        _stack = stack;
        Devices = new PicoTree(Compare, error => stack.SetError((PicoError)error));
    }

    private static int Compare(object first, object second)
    {
        uint a = ((PicoDevice)first).Hash;
        uint b = ((PicoDevice)second).Hash;
        if (a < b)
            return -1;
        if (a > b)
            return 1;
        return 0;
    }

#if PICO_SUPPORT_IPV6
    private const uint NeighborReachableTime = 30000;
    private const uint NeighborRetransmitTime = 1000;
    private const byte Ipv6DefaultHop = 64;

    private static ReadOnlySpan<byte> LinkLocalPrefix =>
        [0xfe, 0x80, 0, 0, 0, 0, 0, 0, 0xaa, 0xaa, 0xaa, 0xff, 0xfe, 0xaa, 0xaa, 0xaa];

    private static PicoIp6 Netmask64()
    {
        PicoIp6 mask = default;
        new Span<byte>(mask.Address, 8).Fill(0xff);
        return mask;
    }

#if PICO_SUPPORT_6LOWPAN
    private static bool IsLowpan(PicoDevice device) => (device.HostVariables.LowpanFlags & 1) != 0;

    private object? AddLowpanLink(PicoDevice device, PicoIp6 prefix)
    {
        PicoIp6 address = prefix;
        var info = (PicoSixLowpanInfo*)device.Ethernet;
        NativeMemory.Copy(info->ExtendedAddress.Address, address.Address + 8, PicoAddressing.SixLowpanExtendedSize);
        address.Address[8] ^= 0x02;
        object? link = _stack.AddIpv6LinkWithoutDad(device, address, Netmask64());
        if (link is not null)
        {
            if (_stack.IsIpv6LinkLocal(address))
                _stack.StartLowpanSolicitation(link);
            else
                _stack.RegisterLowpanLink(link);
        }

        return link;
    }
#endif

    private void FinishIpv6Initialization(PicoDevice device, PicoIp6 linkLocal)
    {
        device.HostVariables.BaseTime = NeighborReachableTime;
        device.HostVariables.ReachableTime = (5 + _stack.Random() % 10) * NeighborReachableTime / 10;
        device.HostVariables.RetransmitTime = NeighborRetransmitTime;
        _stack.SolicitRouter(device, linkLocal);
        device.HostVariables.HopLimit = Ipv6DefaultHop;
    }

    internal partial object? AddLocalIpv6Link(PicoDevice device, PicoIp6 prefix)
    {
#if PICO_SUPPORT_6LOWPAN
        if (IsLowpan(device))
            return AddLowpanLink(device, prefix);
#endif
        PicoIp6 address = prefix;
        byte* mac = device.Ethernet->Mac.Address;
        address.Address[8] = (byte)(mac[0] ^ 0x02);
        address.Address[9] = mac[1];
        address.Address[10] = mac[2];
        address.Address[11] = 0xff;
        address.Address[12] = 0xfe;
        address.Address[13] = mac[3];
        address.Address[14] = mac[4];
        address.Address[15] = mac[5];

        object? link = _stack.AddIpv6Link(device, address, Netmask64());
        if (link is not null)
            FinishIpv6Initialization(device, address);
        return link;
    }
#endif

    private int InitializeMac(PicoDevice device, byte* mac)
    {
        try
        {
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_6LOWPAN
            if (IsLowpan(device))
            {
                device.Ethernet = (PicoEthernetDevice*)NativeMemory.AllocZeroed((nuint)sizeof(PicoSixLowpanInfo));
                NativeMemory.Copy(mac, device.Ethernet, (nuint)sizeof(PicoSixLowpanInfo));
            }
            else
#endif
            {
                device.Ethernet = (PicoEthernetDevice*)NativeMemory.AllocZeroed((nuint)sizeof(PicoEthernetDevice));
                NativeMemory.Copy(mac, device.Ethernet->Mac.Address, PicoConstants.EthernetSize);
            }
        }
        catch (OutOfMemoryException)
        {
            _stack.SetError(PicoError.OutOfMemory);
            return -1;
        }

#if PICO_SUPPORT_IPV6
        PicoIp6 linkLocal;
        LinkLocalPrefix.CopyTo(new Span<byte>(linkLocal.Address, PicoConstants.Ipv6Size));
        if (AddLocalIpv6Link(device, linkLocal) is null)
            return -1;
#endif
        return 0;
    }

    internal partial int InitializeRandomIpv6LinkLocal(PicoDevice device)
    {
#if PICO_SUPPORT_IPV6
        if (!NameOf(device).SequenceEqual("loop"u8))
        {
            PicoIp6 linkLocal;
            LinkLocalPrefix.CopyTo(new Span<byte>(linkLocal.Address, PicoConstants.Ipv6Size));
            do
            {
                uint value = _stack.Random();
                linkLocal.Address[8] = (byte)(value & 0xfc);
                linkLocal.Address[9] = (byte)(value >> 8);
                linkLocal.Address[10] = (byte)(value >> 16);
                linkLocal.Address[11] = (byte)(value >> 24);
                value = _stack.Random();
                linkLocal.Address[12] = (byte)value;
                linkLocal.Address[13] = (byte)(value >> 8);
                linkLocal.Address[14] = (byte)(value >> 16);
                linkLocal.Address[15] = (byte)(value >> 24);
                _stack.FeedRandom(device.Hash);
            }
            while (_stack.FindIpv6Link(linkLocal) is not null);

            if (_stack.AddIpv6Link(device, linkLocal, Netmask64()) is null)
                return -1;
        }
#endif
        return 0;
    }

    private int InitializeWithoutMac(PicoDevice device)
    {
        if (InitializeRandomIpv6LinkLocal(device) < 0)
            return -1;
        device.Ethernet = null;
        return 0;
    }

    internal partial int Initialize(PicoDevice device, ReadOnlySpan<byte> name, byte* mac)
    {
        int length = Math.Min(CString(name).Length, PicoDevice.MaxNameLength);
        name[..length].CopyTo(device.Name);
        device.Hash = PicoConstants.Hash(device.Name.AsSpan(0, length));
        _inputNode = _outputNode = null;

        bool registered = false;
        bool identityAllocated = false;
        bool initialized = false;
        try
        {
            device.Input = new PicoQueue();
            device.Output = new PicoQueue();
            if (Devices.Insert(device) is not null)
                return -1;
            registered = true;
            device.Handle = GCHandle.Alloc(device);
            identityAllocated = true;

            if (device.Mtu == 0)
                device.Mtu = DefaultMtu;

#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_6LOWPAN
            if (IsLowpan(device) && device.Mode == PicoLinkLayerMode.Ethernet)
                return -1;
#endif
            int result = 0;
            if (mac != null)
                result = InitializeMac(device, mac);
            else if (device.Mode == PicoLinkLayerMode.Ethernet)
                result = InitializeWithoutMac(device);
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_6LOWPAN
            else
            {
                Debug.WriteLine("Link local address to be formed based on EUI-64");
                return -1;
            }
#endif
            initialized = result == 0;
            return result;
        }
        catch (OutOfMemoryException)
        {
            return -1;
        }
        finally
        {
            if (!initialized)
            {
                try
                {
                    if (registered)
                        Devices.Delete(device);
                    ReleaseStorage(device, true);
                }
                finally
                {
                    if (identityAllocated)
                        device.Handle.Free();
                }
            }
        }
    }

    private static void DestroyQueue(PicoQueue? queue)
    {
        if (queue is null)
            return;
        queue.Deinitialize();
        queue.Empty();
    }

    internal partial void Destroy(PicoDevice device)
    {
        try
        {
            ReleaseStorage(device, device.Mode == PicoLinkLayerMode.Ethernet);
#if PICO_SUPPORT_IPV4
            _stack.CleanupIpv4Links(device);
#endif
#if PICO_SUPPORT_IPV6
            _stack.CleanupIpv6Links(device);
#endif
            Devices.Delete(device);
            device.Destroy?.Invoke(device);
        }
        finally
        {
            _inputNode = _outputNode = null;
            if (device.Handle.IsAllocated)
                device.Handle.Free();
        }
    }

    private static void ReleaseStorage(PicoDevice device, bool freeEthernet)
    {
        DestroyQueue(device.Input);
        DestroyQueue(device.Output);
        device.Input = device.Output = null;
        if (freeEthernet)
        {
            NativeMemory.Free(device.Ethernet);
            device.Ethernet = null;
        }
    }

    private static int ServeInterrupt(PicoDevice device, int score)
    {
        if (device.ServingInterrupt != 0 && device.DeferredInterrupt is { } interrupt)
            score = interrupt(device, score);
        return score;
    }

    private static int ServePolling(PicoDevice device, int score) => device.Poll?.Invoke(device, score) ?? score;

    private int LoopInput(PicoDevice device, int score)
    {
        PicoQueue queue = device.Input!;
        while (score > 0)
        {
            if (queue.Frames == 0)
                break;

            PicoFrame* frame = queue.Dequeue();
            if (frame != null)
            {
                _stack.ReceiveDatalink(frame);
                score--;
            }
        }
        return score;
    }

    private bool SendToDeviceBusy(PicoDevice device, PicoFrame* frame)
    {
#if PICO_SUPPORT_IPV6 && PICO_SUPPORT_6LOWPAN
        if (IsLowpan(device))
            return _stack.SendLowpan(device, frame) <= 0;
#endif
        return device.Send!(device, frame->Start, unchecked((int)frame->Length)) <= 0;
    }

    private int LoopOutput(PicoDevice device, int score)
    {
        PicoQueue queue = device.Output!;
        while (score > 0)
        {
            if (queue.Frames == 0)
                break;

            PicoFrame* frame = queue.Peek();
            if (frame == null)
                break;

            if (SendToDeviceBusy(device, frame))
                break;

            frame = queue.Dequeue();
            PicoFrameOperations.Discard(frame);
            score--;
        }
        return score;
    }

    private int LoopDevice(PicoDevice device, int score, int direction)
    {
        score = ServeInterrupt(device, score);
        score = ServePolling(device, score);
        return direction == PicoProtocolScheduler.DirectionOut ? LoopOutput(device, score) : LoopInput(device, score);
    }

    private PicoTreeNode RoundRobinStart(int direction)
    {
        _inputNode ??= PicoTree.FirstNode(Devices.Root);
        _outputNode ??= PicoTree.FirstNode(Devices.Root);
        return direction == PicoProtocolScheduler.DirectionIn ? _inputNode : _outputNode;
    }

    private void RoundRobinEnd(int direction, PicoTreeNode last)
    {
        if (direction == PicoProtocolScheduler.DirectionIn)
            _inputNode = last;
        else
            _outputNode = last;
    }

    internal partial int Loop(int score, int direction)
    {
        PicoTreeNode node = RoundRobinStart(direction);
        var next = (PicoDevice?)node.Key;
        PicoDevice? start = next;

        while (score > MinimumLoopScore && next is not null)
        {
            score = LoopDevice(next, score, direction);
            node = PicoTree.Next(node)!;
            next = (PicoDevice?)node.Key;
            if (next is null)
            {
                node = PicoTree.FirstNode(Devices.Root);
                next = (PicoDevice?)node.Key;
            }
            if (next == start)
                break;
        }

        RoundRobinEnd(direction, node);
        return score;
    }

    internal partial PicoDevice? GetDevice(ReadOnlySpan<byte> name)
    {
        ReadOnlySpan<byte> key = CString(name);
        foreach (PicoTreeNode node in Devices.Traverse())
        {
            var device = (PicoDevice)node.Key!;
            if (key.SequenceEqual(NameOf(device)))
                return device;
        }
        return null;
    }

    internal partial int Broadcast(PicoFrame* frame)
    {
        bool sent = false;
        try
        {
            foreach (PicoTreeNode node in Devices.Traverse())
            {
                var device = (PicoDevice)node.Key!;
                int result;
                if (device.Identity != frame->Device)
                {
                    PicoFrame* copy = PicoFrameOperations.Copy(frame);
                    if (copy == null)
                        break;

                    try
                    {
                        copy->Device = device.Identity;
                        result = device.Send!(device, copy->Start, unchecked((int)copy->Length));
                    }
                    finally
                    {
                        PicoFrameOperations.Discard(copy);
                    }
                }
                else
                {
                    result = device.Send!(device, frame->Start, unchecked((int)frame->Length));
                }

                if (result > 0)
                    sent = true;
            }
            return sent ? unchecked((int)frame->Length) : -1;
        }
        finally
        {
            PicoFrameOperations.Discard(frame);
        }
    }

    internal static partial int GetLinkState(PicoDevice device) => device.LinkState?.Invoke(device) ?? 1;

    private static ReadOnlySpan<byte> NameOf(PicoDevice device) => CString(device.Name);

    private static ReadOnlySpan<byte> CString(ReadOnlySpan<byte> bytes)
    {
        int end = bytes.IndexOf((byte)0);
        return end < 0 ? bytes : bytes[..end];
    }
}
