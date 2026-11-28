using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed partial class PicoDhcpServer
{
    private const uint OpenDns = 0xdede43d0;
    private const uint DefaultPoolStart = 0x64000000;
    private const uint DefaultPoolEnd = 0xfe000000;
    private const uint DefaultLeaseTime = 0x78000000;
    private const int MaximumMessageSize = 1500 - 20 - 8;
    private const ushort SocketEventRead = 1;
    private const int ErrorNoEntry = 2;
    private const int ErrorOutOfMemory = 12;
    private const int ErrorInvalidArgument = 22;
    private const int HardwareAddressOffset = 28;

    private enum State
    {
        Discover,
        Offer,
        Request,
        Bound,
        Renewing
    }

    private sealed class Negotiation
    {
        internal State State;
        internal PicoDhcpServerSetting Settings = null!;
        internal PicoIp4 ClientAddress;
        internal readonly byte[] HardwareAddress = new byte[PicoConstants.EthernetSize];
        internal bool Broadcast;
    }

    private readonly IPicoDhcpStack _stack;
    private readonly PicoTree _settings;
    private readonly PicoTree _negotiations;

    internal PicoDhcpServer(IPicoDhcpStack stack)
    {
        _stack = stack;
        _settings = new PicoTree(CompareSettings, error => _stack.Error = error);
        _negotiations = new PicoTree(CompareNegotiations, error => _stack.Error = error);
    }

    private static bool IpAddressIsInRange(Negotiation negotiation, uint value)
    {
        uint hostAddress = BinaryPrimitives.ReverseEndianness(value);
        if (hostAddress < BinaryPrimitives.ReverseEndianness(negotiation.Settings.PoolStart))
            return false;
        if (hostAddress > BinaryPrimitives.ReverseEndianness(negotiation.Settings.PoolEnd))
            return false;
        return true;
    }

    private static int CompareSettings(object left, object right)
    {
        nuint a = ((PicoDhcpServerSetting)left).Device;
        nuint b = ((PicoDhcpServerSetting)right).Device;
        if (a == b)
            return 0;
        return a < b ? -1 : 1;
    }

    private static int CompareNegotiations(object left, object right) =>
        ((Negotiation)left).HardwareAddress.AsSpan().SequenceCompareTo(((Negotiation)right).HardwareAddress);

    private static void SetDefaultPoolStart(PicoDhcpServerSetting settings)
    {
        if (settings.PoolStart == 0)
            settings.PoolStart = (settings.ServerIp.Address & settings.Netmask.Address) | DefaultPoolStart;
    }

    private static void SetDefaultPoolEnd(PicoDhcpServerSetting settings)
    {
        if (settings.PoolEnd == 0)
            settings.PoolEnd = (settings.ServerIp.Address & settings.Netmask.Address) | DefaultPoolEnd;
    }

    private static void SetDefaultLeaseTime(PicoDhcpServerSetting settings)
    {
        if (settings.LeaseTime == 0)
            settings.LeaseTime = DefaultLeaseTime;
    }

    private PicoDhcpServerSetting? TryOpenSocket(PicoDhcpServerSetting settings)
    {
        ushort port = PicoDhcpCommon.ServerPort;
        settings.Socket = _stack.SocketOpen(PicoAddressing.ProtocolIpv4, PicoAddressing.ProtocolUdp, Wakeup);
        if (settings.Socket == 0)
        {
            Log($"DHCP server ERROR: failure opening socket ({_stack.Error})");
            return null;
        }
        bool inserted = false;
        try
        {
            if (_stack.SocketBind(settings.Socket, settings.ServerIp, ref port) < 0)
            {
                Log($"DHCP server ERROR: failure binding socket ({_stack.Error})");
                return null;
            }
            if (_settings.Insert(settings) is not null)
            {
                Log("DHCP server ERROR: could not insert settings in tree");
                return null;
            }
            inserted = true;
            return settings;
        }
        finally
        {
            if (!inserted)
                _stack.SocketDeleteImmediate(settings.Socket);
        }
    }

    private PicoDhcpServerSetting? AddSetting(PicoDhcpServerSetting setting)
    {
        PicoDhcpIpv4Link? link = _stack.Ipv4LinkGet(setting.ServerIp);
        if (link is null)
        {
            _stack.Error = ErrorInvalidArgument;
            return null;
        }
        var test = new PicoDhcpServerSetting { Device = setting.Device };
        if (_settings.FindKey(test) is not null)
        {
            _stack.Error = ErrorInvalidArgument;
            return null;
        }

        PicoDhcpServerSetting settings;
        try
        {
            settings = new PicoDhcpServerSetting
            {
                LeaseTime = setting.LeaseTime,
                PoolStart = setting.PoolStart,
                PoolNext = setting.PoolNext,
                PoolEnd = setting.PoolEnd,
                DnsServer = setting.DnsServer,
                Device = link.Value.Device,
                ServerIp = link.Value.Address,
                Netmask = link.Value.Netmask
            };
        }
        catch (OutOfMemoryException)
        {
            _stack.Error = ErrorOutOfMemory;
            return null;
        }
        SetDefaultLeaseTime(settings);
        SetDefaultPoolEnd(settings);
        SetDefaultPoolStart(settings);
        settings.PoolNext = settings.PoolStart;
        return TryOpenSocket(settings);
    }

    private Negotiation? FindNegotiation(ReadOnlySpan<byte> hardwareAddress)
    {
        var test = new Negotiation();
        hardwareAddress.CopyTo(test.HardwareAddress);
        return (Negotiation?)_negotiations.FindKey(test);
    }

    private void SetClientAddress(Negotiation negotiation)
    {
        PicoIp4? known = _stack.ArpReverseLookup(negotiation.HardwareAddress);
        if (known is null)
        {
            negotiation.ClientAddress.Address = negotiation.Settings.PoolNext;
            negotiation.Settings.PoolNext = BinaryPrimitives.ReverseEndianness(
                unchecked(BinaryPrimitives.ReverseEndianness(negotiation.Settings.PoolNext) + 1));
            _stack.ArpCreateEntry(negotiation.HardwareAddress, negotiation.ClientAddress, negotiation.Settings.Device);
        }
        else
        {
            negotiation.ClientAddress = known.Value;
        }
    }

    private Negotiation? AddNegotiation(nuint device, ReadOnlySpan<byte> hardwareAddress)
    {
        if (FindNegotiation(hardwareAddress) is not null)
            return null;
        Negotiation negotiation;
        try
        {
            negotiation = new Negotiation { State = State.Discover, Broadcast = true };
        }
        catch (OutOfMemoryException)
        {
            _stack.Error = ErrorOutOfMemory;
            return null;
        }
        hardwareAddress.CopyTo(negotiation.HardwareAddress);
        var test = new PicoDhcpServerSetting { Device = device };
        if (_settings.FindKey(test) is not PicoDhcpServerSetting settings)
        {
            Log("DHCP server WARNING: received DHCP message on unconfigured link");
            return null;
        }
        negotiation.Settings = settings;
        SetClientAddress(negotiation);
        if (_negotiations.Insert(negotiation) is not null)
        {
            Log("DHCP server ERROR: could not insert negotiations in tree");
            return null;
        }
        return negotiation;
    }

    private unsafe void MakeReply(Negotiation negotiation, byte messageType, uint transactionId)
    {
        PicoDhcpServerSetting settings = negotiation.Settings;
        uint dns = settings.DnsServer.Address != 0 ? settings.DnsServer.Address : OpenDns;
        uint broadcast = settings.ServerIp.Address | ~settings.Netmask.Address;
        var destination = new PicoIp4 { Address = PicoConstants.Ipv4Broadcast };
        const int optionsLength = PicoDhcpCommon.MessageTypeLength + PicoDhcpCommon.ServerIdLength
            + PicoDhcpCommon.LeaseTimeLength + PicoDhcpCommon.NetmaskLength + PicoDhcpCommon.RouterLength
            + PicoDhcpCommon.BroadcastLength + PicoDhcpCommon.DnsLength + PicoDhcpCommon.EndLength;
        byte[] packet;
        try
        {
            packet = new byte[sizeof(PicoDhcpHeader) + optionsLength];
        }
        catch (OutOfMemoryException)
        {
            return;
        }
        ref PicoDhcpHeader header = ref MemoryMarshal.AsRef<PicoDhcpHeader>(packet.AsSpan());
        header.Op = PicoDhcpCommon.OpReply;
        header.HardwareType = PicoDhcpCommon.EthernetHardwareType;
        header.HardwareLength = PicoConstants.EthernetSize;
        header.TransactionId = transactionId;
        header.YourAddress = negotiation.ClientAddress.Address;
        header.ServerAddress = settings.ServerIp.Address;
        header.Magic = PicoDhcpCommon.MagicCookie;
        negotiation.HardwareAddress.CopyTo(packet, HardwareAddressOffset);

        int offset = 0;
        offset += PicoDhcpCommon.WriteMessageType(PicoDhcpCommon.OptionAt(packet, offset), messageType);
        offset += PicoDhcpCommon.WriteServerId(PicoDhcpCommon.OptionAt(packet, offset), settings.ServerIp.Address);
        offset += PicoDhcpCommon.WriteLeaseTime(PicoDhcpCommon.OptionAt(packet, offset), settings.LeaseTime);
        offset += PicoDhcpCommon.WriteNetmask(PicoDhcpCommon.OptionAt(packet, offset), settings.Netmask.Address);
        offset += PicoDhcpCommon.WriteRouter(PicoDhcpCommon.OptionAt(packet, offset), settings.ServerIp.Address);
        offset += PicoDhcpCommon.WriteBroadcast(PicoDhcpCommon.OptionAt(packet, offset), broadcast);
        offset += PicoDhcpCommon.WriteDns(PicoDhcpCommon.OptionAt(packet, offset), dns);
        offset += PicoDhcpCommon.WriteEnd(PicoDhcpCommon.OptionAt(packet, offset));

        if (!negotiation.Broadcast)
        {
            destination.Address = header.YourAddress;
        }
        else
        {
            header.Flags |= BinaryPrimitives.ReverseEndianness(PicoDhcpCommon.BroadcastFlag);
            destination.Address = broadcast;
        }
        if (_stack.SocketSendTo(settings.Socket, packet, destination, PicoDhcpCommon.ClientPort) < 0)
            Log($"DHCP server WARNING: failure sending: {_stack.Error}!");
    }

    private static void ParseMessageType(ReadOnlySpan<byte> option, ref byte messageType)
    {
        if (option[0] == PicoDhcpCommon.OptMessageType && option.Length >= PicoDhcpCommon.MessageTypeLength)
        {
            messageType = option[2];
            Log($"DHCP server: message type {messageType}");
        }
    }

    private static void ParseRequestedIp(ReadOnlySpan<byte> option, ref PicoIp4 requestedIp)
    {
        if (option[0] == PicoDhcpCommon.OptRequestedIp && option.Length >= PicoDhcpCommon.RequestedIpLength)
            requestedIp.Address = BinaryPrimitives.ReadUInt32LittleEndian(option[2..]);
    }

    private static void ParseServerId(ReadOnlySpan<byte> option, ref PicoIp4 serverId)
    {
        if (option[0] == PicoDhcpCommon.OptServerId && option.Length >= PicoDhcpCommon.ServerIdLength)
            serverId.Address = BinaryPrimitives.ReadUInt32LittleEndian(option[2..]);
    }

    private void MakeReplyToRequest(Negotiation negotiation, bool boundIsValid, uint transactionId)
    {
        if (negotiation.State == State.Bound && boundIsValid)
            MakeReply(negotiation, PicoDhcpCommon.MessageAck, transactionId);
        if (negotiation.State == State.Offer)
        {
            negotiation.State = State.Bound;
            MakeReply(negotiation, PicoDhcpCommon.MessageAck, transactionId);
        }
    }

    private void MakeReplyToDiscoverOrRequest(Negotiation negotiation, byte messageType, bool boundIsValid, uint transactionId)
    {
        if (messageType == PicoDhcpCommon.MessageDiscover)
        {
            MakeReply(negotiation, PicoDhcpCommon.MessageOffer, transactionId);
            negotiation.State = State.Offer;
        }
        else if (messageType == PicoDhcpCommon.MessageRequest)
        {
            MakeReplyToRequest(negotiation, boundIsValid, transactionId);
        }
    }

    private void ParseOptions(Negotiation negotiation, PicoDhcpHeader header, ReadOnlySpan<byte> options)
    {
        int offset = 0;
        byte messageType = 0;
        PicoIp4 requestedIp = default;
        PicoIp4 serverId = default;
        do
        {
            ReadOnlySpan<byte> option = options[offset..];
            ParseMessageType(option, ref messageType);
            ParseRequestedIp(option, ref requestedIp);
            ParseServerId(option, ref serverId);
        } while (PicoDhcpCommon.NextOption(options, ref offset) != -1);
        MakeReplyToDiscoverOrRequest(negotiation, messageType,
            requestedIp.Address == 0 && serverId.Address == 0 && header.ClientAddress == negotiation.ClientAddress.Address,
            header.TransactionId);
    }

    private unsafe void Receive(nuint socket, ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < sizeof(PicoDhcpHeader))
            return;
        ReadOnlySpan<byte> options = buffer[sizeof(PicoDhcpHeader)..];
        if (!PicoDhcpCommon.AreOptionsValid(options))
            return;
        PicoDhcpHeader header = MemoryMarshal.Read<PicoDhcpHeader>(buffer);
        nuint device = _stack.Ipv4LinkFind(_stack.SocketLocalAddress(socket));
        ReadOnlySpan<byte> hardwareAddress = buffer.Slice(HardwareAddressOffset, PicoConstants.EthernetSize);
        Negotiation? negotiation = FindNegotiation(hardwareAddress) ?? AddNegotiation(device, hardwareAddress);
        if (negotiation is null || !IpAddressIsInRange(negotiation, negotiation.ClientAddress.Address))
            return;
        ParseOptions(negotiation, header, options);
    }

    private void Wakeup(ushort events, nuint socket)
    {
        Span<byte> buffer = stackalloc byte[MaximumMessageSize];
        buffer.Clear();
        if (events != SocketEventRead)
            return;
        int received = _stack.SocketReceiveFrom(socket, buffer);
        if (received < 0)
            return;
        Receive(socket, buffer[..received]);
    }

    internal partial int Initiate(PicoDhcpServerSetting? setting)
    {
        if (setting is null || setting.ServerIp.Address == 0)
        {
            _stack.Error = ErrorInvalidArgument;
            return -1;
        }
        return AddSetting(setting) is null ? -1 : 0;
    }

    private static int FreeNegotiation(ref object? item) => 0;

    internal partial int Destroy(nuint device)
    {
        var test = new PicoDhcpServerSetting { Device = device };
        if (_settings.FindKey(test) is not PicoDhcpServerSetting found)
        {
            _stack.Error = ErrorNoEntry;
            return -1;
        }
        try
        {
            _stack.SocketClose(found.Socket);
        }
        finally
        {
            _settings.Delete(found);
            _stack.TreeDestroy(_negotiations, FreeNegotiation);
        }
        return 0;
    }

    private int FreeSetting(ref object? item)
    {
        _stack.SocketDeleteImmediate(((PicoDhcpServerSetting)item!).Socket);
        return 0;
    }

    internal partial void Deinitialize()
    {
        try
        {
            _stack.TreeDestroy(_settings, FreeSetting);
        }
        finally
        {
            _stack.TreeDestroy(_negotiations, FreeNegotiation);
        }
    }

    [Conditional("DEBUG_DHCP_SERVER")]
    private static void Log(string message) => Trace.TraceInformation(message);
}
