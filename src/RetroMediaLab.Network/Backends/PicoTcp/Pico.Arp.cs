using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Network.Backends.PicoTcp;

internal sealed unsafe partial class PicoArp
{
    private const ulong Timeout = 600000;
    private const ulong RetryDelay = 300;
    private const int MaxPending = 5;
    private const ushort EthernetHardware = 1;
    private const ushort Ipv4Protocol = 0x0800;
    private const ushort ArpProtocol = 0x0806;
    private const ushort RequestOpcode = 1;
    private const ushort ReplyOpcode = 2;
    private const int EthernetSize = PicoConstants.EthernetSize;

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Header
    {
        internal ushort HardwareType;
        internal ushort ProtocolType;
        internal byte HardwareSize;
        internal byte ProtocolSize;
        internal ushort Opcode;
        internal fixed byte SourceMac[EthernetSize];
        internal PicoIp4 Source;
        internal fixed byte DestinationMac[EthernetSize];
        internal PicoIp4 Destination;
    }

    private struct ConflictState
    {
        internal PicoEth Mac;
        internal PicoIp4 Address;
        internal Action<int>? Callback;
    }

    private struct Entry
    {
        internal PicoEth Ethernet;
        internal PicoIp4 Ipv4;
        internal int Status;
        internal ulong Timestamp;
        internal void* Device;
        internal uint Timer;
    }

    private readonly PicoStack _stack;
    private readonly IPicoIpv4Protocol _ipv4;
    private readonly Func<uint> _timeSeconds;
    private readonly PicoTreeDestroy _destroyTree;
    private readonly Action<PicoError> _setError;
    private PicoError _treeError;
    private readonly PicoTree _entries;
    private readonly nint[] _pending = new nint[MaxPending];
    private ConflictState _conflict;
    private int _requestBudget = PicoConstants.ArpMaxRate;

    internal PicoArp(PicoStack stack, IPicoIpv4Protocol ipv4, Func<uint> timeSeconds,
        PicoTreeDestroy destroyTree, Action<PicoError> setError)
    {
        _stack = stack;
        _ipv4 = ipv4;
        _timeSeconds = timeSeconds;
        _destroyTree = destroyTree;
        _setError = setError;
        _entries = new PicoTree(CompareEntries, error => _treeError = (PicoError)error);
    }

    private static int CompareEntries(object left, object right) =>
        ((Entry*)(nint)left)->Ipv4.Address.CompareTo(((Entry*)(nint)right)->Ipv4.Address);

    private void TriggerQueuedFrames()
    {
        for (int i = 0; i < _pending.Length; i++)
        {
            var frame = (PicoFrame*)_pending[i];
            if (frame != null)
            {
                if (_stack.SendDatalink(frame) <= 0)
                    PicoFrameOperations.Discard(frame);

                _pending[i] = 0;
            }
        }
    }

    private void UpdateRequestBudget(ulong now, nint unused)
    {
        if (_requestBudget < PicoConstants.ArpMaxRate)
            _requestBudget++;

        if (_stack.AddTimer(PicoConstants.ArpInterval / PicoConstants.ArpMaxRate, UpdateRequestBudget, 0) == 0)
            Log("ARP: Failed to start update_max_arps timer");
    }

    internal partial void Initialize()
    {
        if (_stack.AddTimer(PicoConstants.ArpInterval / PicoConstants.ArpMaxRate, UpdateRequestBudget, 0) == 0)
            Log("ARP: Failed to start update_max_arps timer");
    }

    private Entry* FindEntry(PicoIp4 address)
    {
        Entry key = default;
        key.Ipv4 = address;
        return _entries.FindKey((nint)(&key)) is nint found ? (Entry*)found : null;
    }

    internal partial PicoEth* Lookup(PicoIp4* destination)
    {
        Entry* entry = FindEntry(*destination);
        return entry != null && entry->Status != Stale ? &entry->Ethernet : null;
    }

    internal partial PicoIp4* ReverseLookup(PicoEth* destination)
    {
        foreach (PicoTreeNode node in _entries.Traverse())
        {
            var entry = (Entry*)(nint)node.Key!;
            if (Mac(entry->Ethernet.Address).SequenceEqual(Mac(destination->Address)))
                return &entry->Ipv4;
        }

        return null;
    }

    private void Unreachable(PicoIp4* address)
    {
        foreach (nint pointer in _pending)
        {
            var frame = (PicoFrame*)pointer;
            if (frame == null)
                continue;

            var header = (PicoIpv4Header*)frame->NetworkHeader;
            PicoIp4 destination = _ipv4.GetRouteGateway(&header->Destination);
            if (destination.Address == 0)
                destination = header->Destination;

            if (destination.Address == address->Address && !_stack.SourceIsLocal(frame))
                _stack.NotifyDestinationUnreachable(frame);
        }
    }

    private void Retry(PicoFrame* frame, PicoIp4* address)
    {
        if (++frame->FailureCount < 4)
        {
            Log($"================= ARP REQUIRED: {frame->FailureCount} =============");
            Request(PicoDevice.FromIdentity(frame->Device), address, Query);
        }
        else
        {
            Unreachable(address);
        }
    }

    internal partial PicoEth* Get(PicoFrame* frame)
    {
        var header = (PicoIpv4Header*)frame->NetworkHeader;
        if (header == null)
            return null;

        PicoIpv4Link* link = _ipv4.GetLink(&header->Destination);
        if (link != null)
            return &PicoDevice.FromIdentity(link->Device).Ethernet->Mac;

        PicoIp4 gateway = _ipv4.GetRouteGateway(&header->Destination);
        PicoIp4* destination = gateway.Address != 0 ? &gateway : &header->Destination;
        PicoEth* mac = Lookup(destination);
        if (mac == null)
            Retry(frame, destination);

        return mac;
    }

    internal partial void Postpone(PicoFrame* frame)
    {
        for (int i = 0; i < _pending.Length; i++)
        {
            if (_pending[i] == 0)
            {
                if (frame->FailureCount < 4)
                    _pending[i] = (nint)frame;

                return;
            }
        }
    }

#if DEBUG_ARP
    private void DumpEntries()
    {
        foreach (PicoTreeNode node in _entries.Traverse())
        {
            var entry = (Entry*)(nint)node.Key!;
            byte* address = entry->Ethernet.Address;
            Log($"ARP to  {entry->Ipv4.Address:x8}, mac: {address[0]:x2}:{address[1]:x2}:{address[2]:x2}:{address[3]:x2}:{address[4]:x2}:{address[5]:x2}");
        }
    }
#endif

    private void Expire(ulong now, nint argument)
    {
        var entry = (Entry*)argument;
        ulong expiration = unchecked(entry->Timestamp + Timeout);
        if (now >= expiration)
        {
            entry->Status = Stale;
            Log("ARP: Setting arp_status to STALE");
            Request(PicoDevice.FromIdentity(entry->Device), &entry->Ipv4, Query);
        }
        else if (_stack.AddTimer(expiration - now, Expire, argument) == 0)
        {
            Log("ARP: Failed to start expiration timer, destroying arp entry");
            _entries.Delete(argument);
            NativeMemory.Free(entry);
        }
    }

    private int AddEntry(Entry* entry)
    {
        entry->Status = Reachable;
        entry->Timestamp = _timeSeconds();
        if (_entries.Insert((nint)entry) is not null)
        {
            _setError(_treeError);
            Log("ARP: Failed to insert new entry in tree");
            return -1;
        }

        Log("ARP ## reachable.");
        TriggerQueuedFrames();
        if (_stack.AddTimer(Timeout, Expire, (nint)entry) == 0)
        {
            Log("ARP: Failed to start expiration timer");
            _entries.Delete((nint)entry);
            return -1;
        }

        return 0;
    }

    internal partial int CreateEntry(byte* hardwareAddress, PicoIp4 address, PicoDevice device)
    {
        Entry* entry;
        try
        {
            entry = (Entry*)NativeMemory.AllocZeroed((nuint)sizeof(Entry));
        }
        catch (OutOfMemoryException)
        {
            _setError(PicoError.OutOfMemory);
            return -1;
        }

        Mac(hardwareAddress).CopyTo(Mac(entry->Ethernet.Address));
        entry->Ipv4 = address;
        entry->Device = device.Identity;
        if (AddEntry(entry) < 0)
        {
            NativeMemory.Free(entry);
            return -1;
        }

        return 0;
    }

    private void CheckConflict(Header* header)
    {
        if (_conflict.Callback is null)
            return;

        fixed (byte* mac = _conflict.Mac.Address)
        {
            if (_conflict.Address.Address == header->Source.Address
                && !Mac(header->SourceMac).SequenceEqual(Mac(mac)))
                _conflict.Callback!(Conflict);
        }

        if (header->Source.Address == 0 && header->Destination.Address == _conflict.Address.Address)
            _conflict.Callback!(ConflictProbe);
    }

    private Entry* LookupIncomingEntry(PicoFrame* frame)
    {
        var header = (Header*)frame->NetworkHeader;
        Entry* entry = FindEntry(header->Source);
        if (entry != null)
        {
            if (entry->Status == Stale)
            {
                _entries.Delete((nint)entry);
                if (AddEntry(entry) < 0)
                {
                    Log("ARP: Failed to re-insert stale arp entry");
                    NativeMemory.Free(entry);
                    entry = null;
                }
            }
            else
            {
                Mac(header->SourceMac).CopyTo(Mac(entry->Ethernet.Address));
                Log("ARP entry updated!");
                entry->Timestamp = _timeSeconds();
            }
        }

        return entry;
    }

    private static int CheckIncomingHeaderType(Header* header)
    {
        if (header->HardwareType != Wire(EthernetHardware) || header->ProtocolType != Wire(Ipv4Protocol))
            return -1;
        return 0;
    }

    private static int CheckIncomingHeader(PicoFrame* frame, out PicoIp4 destination)
    {
        Header* header = (Header*)frame->NetworkHeader;
        if (header == null)
        {
            destination = default;
            return -1;
        }

        destination = header->Destination;

        if (CheckIncomingHeaderType(header) < 0 || (header->SourceMac[0] & 1) != 0)
            return -1;

        return 0;
    }

    private static void ReplyOnRequest(PicoFrame* frame, PicoIp4 local)
    {
        var header = (Header*)frame->NetworkHeader;
        var ethernet = (PicoEthernetHeader*)frame->DatalinkHeader;
        if (header->Opcode != Wire(RequestOpcode))
            return;

        PicoDevice device = PicoDevice.FromIdentity(frame->Device);
        header->Opcode = Wire(ReplyOpcode);
        Mac(header->SourceMac).CopyTo(Mac(header->DestinationMac));
        Mac(device.Ethernet->Mac.Address).CopyTo(Mac(header->SourceMac));
        header->Destination = header->Source;
        header->Source = local;

        Mac(ethernet->Source).CopyTo(Mac(ethernet->Destination));
        Mac(device.Ethernet->Mac.Address).CopyTo(Mac(ethernet->Source));
        frame->Start = frame->DatalinkHeader;
        frame->Length = (uint)(PicoEthernetHeader.Size + sizeof(Header));
        device.Send!(device, frame->Start, (int)frame->Length);
    }

    private int CheckFlooding(PicoFrame* frame, PicoIp4 local)
    {
        var header = (Header*)frame->NetworkHeader;
        PicoDevice? link = _ipv4.FindLinkDevice(&local);
        void* linkDevice = link is null ? null : link.Identity;
        if (linkDevice == frame->Device && header->Opcode == Wire(RequestOpcode))
        {
            if (_requestBudget == 0)
                return -1;

            _requestBudget--;
        }

        return linkDevice != frame->Device ? -1 : 0;
    }

    private int ProcessIncoming(PicoFrame* frame, Header* header, Entry* found)
    {
        if (CheckIncomingHeader(frame, out PicoIp4 local) < 0
            || CheckFlooding(frame, local) < 0
            || (found == null && (header->Source.Address == 0
                || CreateEntry(header->SourceMac, header->Source, PicoDevice.FromIdentity(frame->Device)) < 0)))
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        ReplyOnRequest(frame, local);
#if DEBUG_ARP
        DumpEntries();
#endif
        PicoFrameOperations.Discard(frame);
        return 0;
    }

    internal partial int Receive(PicoFrame* frame)
    {
        var header = (Header*)frame->NetworkHeader;
        if (header == null)
        {
            PicoFrameOperations.Discard(frame);
            return -1;
        }

        CheckConflict(header);
        Entry* found = LookupIncomingEntry(frame);
        return ProcessIncoming(frame, header, found);
    }

    private static int TransmitRequest(PicoDevice device, PicoFrame* frame, PicoIp4* source, PicoIp4* destination, byte type)
    {
        var header = (Header*)(frame->Start + PicoEthernetHeader.Size);
        header->HardwareType = Wire(EthernetHardware);
        header->ProtocolType = Wire(Ipv4Protocol);
        header->HardwareSize = EthernetSize;
        header->ProtocolSize = (byte)sizeof(PicoIp4);
        header->Opcode = Wire(RequestOpcode);
        Mac(device.Ethernet->Mac.Address).CopyTo(Mac(header->SourceMac));

        switch (type)
        {
            case Announce:
                header->Source = *destination;
                header->Destination = *destination;
                break;
            case Probe:
                header->Source.Address = 0;
                header->Destination = *destination;
                break;
            case Query:
                header->Source = *source;
                header->Destination = *destination;
                break;
            default:
                PicoFrameOperations.Discard(frame);
                return -1;
        }

        Log("Sending arp request.");
        int result = device.Send!(device, frame->Start, (int)frame->Length);
        PicoFrameOperations.Discard(frame);
        return result;
    }

    internal partial int Request(PicoDevice device, PicoIp4* destination, byte type)
    {
        PicoFrame* frame = PicoFrameOperations.Allocate((uint)(PicoEthernetHeader.Size + sizeof(Header)));
        if (frame == null)
            return -1;

        PicoIp4* source = null;
        if (type == Query)
        {
            source = _ipv4.FindSource(destination);
            if (source == null)
            {
                PicoFrameOperations.Discard(frame);
                return -1;
            }
        }

        Log($"QUERY: {destination->Address:x8}");
        var ethernet = (PicoEthernetHeader*)frame->Start;
        Mac(device.Ethernet->Mac.Address).CopyTo(Mac(ethernet->Source));
        PicoAddressing.EthernetAll.CopyTo(Mac(ethernet->Destination));
        ethernet->Protocol = Wire(ArpProtocol);
        return TransmitRequest(device, frame, source, destination, type);
    }

    internal partial int GetNeighbors(PicoDevice device, PicoIp4* neighbors, int maxLength)
    {
        int count = 0;
        foreach (PicoTreeNode node in _entries.Traverse())
        {
            var entry = (Entry*)(nint)node.Key!;
            if (entry->Device == device.Identity)
            {
                neighbors[count++] = entry->Ipv4;
                if (count >= maxLength)
                    return count;
            }
        }

        return count;
    }

    internal partial void RegisterIpConflict(PicoIp4* address, PicoEth* mac, Action<int>? callback)
    {
        _conflict.Callback = callback;
        _conflict.Address = *address;
        if (mac != null)
        {
            PicoEth value = _conflict.Mac;
            Mac(mac->Address).CopyTo(Mac(value.Address));
            _conflict.Mac = value;
        }
    }

    private static int FreeEntry(ref object? entry)
    {
        NativeMemory.Free((void*)(nint)entry!);
        return 0;
    }

    internal partial void Deinitialize()
    {
        for (int i = 0; i < _pending.Length; i++)
        {
            if (_pending[i] != 0)
            {
                PicoFrameOperations.Discard((PicoFrame*)_pending[i]);
                _pending[i] = 0;
            }
        }

        _destroyTree(_entries, FreeEntry);
        _conflict = default;
        _requestBudget = PicoConstants.ArpMaxRate;
    }

    private static ushort Wire(ushort value) => BitConverter.IsLittleEndian
        ? BinaryPrimitives.ReverseEndianness(value)
        : value;

    private static Span<byte> Mac(byte* address) => new(address, EthernetSize);

    [Conditional("DEBUG_ARP")]
    private static void Log(string message) => Debug.WriteLine(message);
}
