using System.Buffers.Binary;
using System.Diagnostics;
#if DEBUG_PPP
using System.IO;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal enum PicoPppModemState
{
    Initial,
    Reset,
    Echo,
    Creg,
    Cgreg,
    Cgdcont,
    Cgatt,
    Dial,
    Connected,
    Max,
}

internal enum PicoPppModemEvent
{
    Start,
    Stop,
    Ok,
    Connect,
    Timeout,
    Max,
}

internal enum LcpState
{
    Initial,
    Starting,
    Closed,
    Stopped,
    Closing,
    Stopping,
    RequestSent,
    AcknowledgeReceived,
    AcknowledgeSent,
    Opened,
}

internal enum LcpEvent
{
    Up,
    Down,
    Open,
    Close,
    TimeoutPositive,
    TimeoutNegative,
    ConfigureRequestPositive,
    ConfigureRequestNegative,
    ConfigureAck,
    ConfigureNakOrReject,
    TerminateRequest,
    TerminateAck,
    UnknownCode,
    RejectPositive,
    RejectNegative,
    EchoOrDiscard,
}

internal enum AuthState
{
    Initial,
    Starting,
    ResponseSent,
    RequestSent,
    Authenticated,
}

internal enum AuthEvent
{
    UpNone,
    UpPap,
    UpChap,
    Down,
    Challenge,
    Acknowledge,
    Reject,
    Timeout,
}

internal interface IPicoPppNetwork
{
    void AddIpv4Link(PicoPppDevice device, PicoIp4 ip, PicoIp4 netmask);
    object? GetIpv4Link(PicoPppDevice device);
    void AddIpv4Route(PicoIp4 destination, PicoIp4 netmask, PicoIp4 gateway, int metric, object? link);
#if PICO_SUPPORT_DNS_CLIENT
    void AddDnsServer(PicoIp4 address);
#endif
}

internal enum IpcpEvent
{
    Up,
    Down,
    ConfigureRequestPositive,
    ConfigureRequestNegative,
    ConfigureAck,
    ConfigureNakOrReject,
    Timeout,
}

internal enum PicoPppIpcpState
{
    Initial,
    RequestSent,
    AcknowledgeReceived,
    AcknowledgeSent,
    Opened,
    Max,
}

internal sealed unsafe class PicoPppDevice : PicoDevice
{
    internal bool AutoReconnect;
    internal uint TimerId;
    internal PicoPppSerialSetSpeed? SerialSetSpeed;
    internal PicoPppModemState ModemState;
    internal readonly byte[] Apn = new byte[134];
    internal byte TimerFlags;
    internal int TimerValue;
    internal byte TimerCount;
    internal byte FrameId;
    internal LcpState LcpState;
    internal ushort LocalLcpOptions;
    internal ushort RejectedLcpOptions;
    internal ushort Auth;
    internal AuthState AuthState;
    internal uint IpcpAllowedFields;
    internal uint IpcpIp;
    internal uint IpcpPeerIp;
    internal uint IpcpDns1;
    internal uint IpcpDns2;
    internal byte[] LastIpcpRequest = [];
    internal readonly byte[] Username = new byte[134];
    internal readonly byte[] Password = new byte[134];
    internal byte[] LastChapChallenge = [];
    internal ushort MaximumReceiveUnit;
    internal byte[] LastLcpRequest = [];
    internal PicoPppIpcpState IpcpState;
    internal ushort PeerLcpOptions;
    internal uint AsyncMap;
    internal PicoPppSerialRead? SerialReceive;
    internal PicoDeviceSend? SerialSend;
#if DEBUG_PPP
    internal PicoStack? DiagnosticStack;
#endif
}

internal sealed unsafe partial class PicoPpp : IPicoPppOperations
{
    internal const int HeaderSize = 3;
#if DEBUG_PPP
    private static FileStream? _dumpFile;
    private static uint _lastDumpTime;

    private static void Dump(PicoStack? stack, ReadOnlySpan<byte> data, bool egress)
    {
        if (stack is null || data.IsEmpty)
            return;

        Span<byte> value = stackalloc byte[sizeof(uint)];
        try
        {
            if (_dumpFile is null)
            {
                _dumpFile = new FileStream("ppp.dump", FileMode.Append, FileAccess.Write, FileShare.Read);
                _dumpFile.WriteByte(7);
                BinaryPrimitives.WriteUInt32BigEndian(value, stack.DiagnosticTimeMilliseconds / 1000);
                _dumpFile.Write(value);
                _lastDumpTime = stack.DiagnosticTimeMilliseconds;
            }

            uint delta = unchecked(stack.DiagnosticTimeMilliseconds / 100 - _lastDumpTime / 100);
            if (delta < 256)
            {
                _dumpFile.WriteByte(6);
                _dumpFile.WriteByte((byte)delta);
            }
            else
            {
                _dumpFile.WriteByte(5);
                BinaryPrimitives.WriteUInt32BigEndian(value, delta);
                _dumpFile.Write(value);
            }
            _lastDumpTime = stack.DiagnosticTimeMilliseconds;

            _dumpFile.WriteByte(egress ? (byte)1 : (byte)2);
            BinaryPrimitives.WriteUInt16BigEndian(value, unchecked((ushort)data.Length));
            _dumpFile.Write(value[..sizeof(ushort)]);
            _dumpFile.Write(data);
        }
        catch (IOException)
        {
            CloseDump();
        }
        catch (UnauthorizedAccessException)
        {
            CloseDump();
        }
    }

    private static void CloseDump()
    {
        try
        {
            _dumpFile?.Dispose();
        }
        catch (IOException)
        {
        }
        finally
        {
            _dumpFile = null;
        }
    }
#endif
    internal const int ProtocolSlotSize = 2;
    internal const int FcsSize = 2;
    internal const int Mtu = 1500;
    internal const int Mru = 1514;
    private const byte Flag = 0x7e;
    private const byte Escape = 0x7d;
    private const byte Address = 0xff;
    private const byte Control = 0x03;
    private const int ProtocolCompression = 7;
    private const int AddressControlCompression = 8;
    private const byte AtS3 = 0x0d;
    private const byte AtS4 = 0x0a;
    private const int MaxPacket = 2048;
    private static readonly byte[] Data = new byte[HeaderSize + ProtocolSlotSize + Mtu + FcsSize + 1];
    private static readonly byte[] ReceiveBuffer = new byte[MaxPacket];
    private static int _receiveLength;
    private static bool _controlEscape;
    private static bool _s3;

    private static bool MustEscape(PicoPppDevice device, byte value)
    {
        switch (value)
        {
            case Flag:
            case Escape:
                return true;
            default:
                if (value >= 0x20)
                    return false;
                return (device.AsyncMap & (1u << value)) != 0;
        }
    }

    private static int SerialSendEscape(PicoPppDevice device, Span<byte> input)
    {
        int count = 0;
        for (int i = 1; i < input.Length - 1; i++)
        {
            if (MustEscape(device, input[i]))
                count++;
        }

        PicoDeviceSend send = device.SerialSend!;
        if (count == 0)
        {
#if DEBUG_PPP
            Dump(device.DiagnosticStack, input, true);
#endif
            fixed (byte* buffer = input)
                return send(device, buffer, input.Length);
        }

        byte[] output;
        try
        {
            output = new byte[input.Length + count];
        }
        catch (OutOfMemoryException)
        {
            return -1;
        }

        output[0] = input[0];
        for (int i = 1, j = 1; i < input.Length - 1; i++)
        {
            if (MustEscape(device, input[i]))
            {
                output[j++] = Escape;
                output[j++] = (byte)(input[i] ^ 0x20);
            }
            else
            {
                output[j++] = input[i];
            }
        }
        output[^1] = input[^1];
#if DEBUG_PPP
        Dump(device.DiagnosticStack, output, true);
#endif

        fixed (byte* buffer = output)
        {
            int result = send(device, buffer, output.Length);
            return result == output.Length ? input.Length : result;
        }
    }

    internal static uint ControlPacketSize(ref uint size)
    {
        const uint prefix = HeaderSize + ProtocolSlotSize;
        size += prefix;
        size += FcsSize;
        size++;
        return prefix;
    }

    private static ushort FcsCharacter(ushort oldCrc, byte value)
    {
        ushort word = (ushort)((oldCrc ^ value) & 0xff);
        word ^= (ushort)((word << 4) & 0xff);
        word = unchecked((ushort)((word << 8) ^ (word << 3) ^ (word >> 4)));
        return (ushort)((oldCrc >> 8) ^ word);
    }

    private static ushort ContinueFcs(ushort fcs, ReadOnlySpan<byte> buffer)
    {
        foreach (byte value in buffer)
            fcs = FcsCharacter(fcs, value);
        return fcs;
    }

    private static ushort FinishFcs(ushort fcs) => (ushort)(fcs ^ 0xffff);

    private static ushort StartFcs(ReadOnlySpan<byte> buffer) => ContinueFcs(0xffff, buffer);

    internal static int VerifyFcs(ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < FcsSize)
            return -1;

        ushort fcs = FinishFcs(StartFcs(buffer[..^FcsSize]));
        if ((fcs >> 8) != buffer[^1] || (fcs & 0xff) != buffer[^2])
        {
            Log($"ppp_fcs_verify: INVALID FCS in packet of len {buffer.Length}");
            return -1;
        }
        return 0;
    }

    internal static int SendControl(PicoPppDevice device, ushort code, Span<byte> packet, bool noEscape)
    {
        if (device.SerialSend is null)
            return packet.Length;

        packet[0] = Flag;
        packet[1] = Address;
        packet[2] = Control;
        packet[3] = (byte)(code & 0xff);
        packet[4] = (byte)(code >> 8);

        ushort fcs = FinishFcs(StartFcs(packet.Slice(1, packet.Length - 4)));
        packet[^3] = (byte)(fcs & 0xff);
        packet[^2] = (byte)(fcs >> 8);
        packet[^1] = Flag;

        uint asyncMap = device.AsyncMap;
        if (noEscape)
            device.AsyncMap = uint.MaxValue;
        try
        {
            SerialSendEscape(device, packet);
        }
        finally
        {
            if (noEscape)
                device.AsyncMap = asyncMap;
        }

        return packet.Length;
    }

    internal int Send(PicoDevice device, void* buffer, int length)
    {
        var ppp = (PicoPppDevice)device;
        Log($" >>>>>>>>> PPP OUT len {length}");
        if (ppp.IpcpState != PicoPppIpcpState.Opened)
            return length;
        if (ppp.SerialSend is null)
            return length;

        int index = 0;
        Data[index++] = Flag;
        if ((ppp.PeerLcpOptions & (1 << AddressControlCompression)) == 0)
        {
            Data[index++] = Address;
            Data[index++] = Control;
        }

        const int fcsStart = 1;
        if ((ppp.PeerLcpOptions & (1 << ProtocolCompression)) == 0)
            Data[index++] = 0;
        Data[index++] = 0x21;
        new ReadOnlySpan<byte>(buffer, length).CopyTo(Data.AsSpan(index));
        index += length;

        ushort fcs = FinishFcs(StartFcs(Data.AsSpan(fcsStart, index - fcsStart)));
        Data[index++] = (byte)(fcs & 0xff);
        Data[index++] = (byte)(fcs >> 8);
        Data[index++] = Flag;

        SerialSendEscape(ppp, Data.AsSpan(0, index));
        return length;
    }

    private const byte ModemTimer = 0x01;
    private const int DefaultTimer = 3;
    private const int DefaultMaxDialTime = 20;

    private enum ModemAction
    {
        None,
        Reset,
        Echo,
        Creg,
        Cgreg,
        Cgdcont,
        Cgatt,
        Dial,
        Connected,
        Disconnected,
    }

    private readonly record struct ModemTransition(PicoPppModemState State, ModemAction Action);

    private static readonly ModemTransition[,] ModemTransitions =
    {
        { new(PicoPppModemState.Reset, ModemAction.Reset), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.Reset) },
        { new(PicoPppModemState.Reset, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Echo, ModemAction.Echo), new(PicoPppModemState.Reset, ModemAction.None), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Echo, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Creg, ModemAction.Creg), new(PicoPppModemState.Echo, ModemAction.None), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Creg, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Cgreg, ModemAction.Cgreg), new(PicoPppModemState.Creg, ModemAction.None), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Cgreg, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Cgdcont, ModemAction.Cgdcont), new(PicoPppModemState.Cgreg, ModemAction.None), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Cgdcont, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Cgatt, ModemAction.Cgatt), new(PicoPppModemState.Cgdcont, ModemAction.None), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Cgatt, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Dial, ModemAction.Dial), new(PicoPppModemState.Cgatt, ModemAction.None), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Dial, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.None), new(PicoPppModemState.Dial, ModemAction.None), new(PicoPppModemState.Connected, ModemAction.Connected), new(PicoPppModemState.Reset, ModemAction.Reset) },
        { new(PicoPppModemState.Connected, ModemAction.None), new(PicoPppModemState.Initial, ModemAction.Disconnected), new(PicoPppModemState.Connected, ModemAction.None), new(PicoPppModemState.Connected, ModemAction.None), new(PicoPppModemState.Connected, ModemAction.None) },
    };

    internal void EvaluateModemState(PicoPppDevice device, PicoPppModemEvent modemEvent, IPicoPppNetwork receiver)
    {
        ModemTransition transition = ModemTransitions[(int)device.ModemState, (int)modemEvent];
        device.ModemState = transition.State;
        switch (transition.Action)
        {
            case ModemAction.Reset:
                SendModemCommand(device, "ATZ\r\n"u8);
                break;
            case ModemAction.Echo:
                SendModemCommand(device, "ATE0\r\n"u8);
                break;
            case ModemAction.Creg:
                SendModemCommand(device, "AT+CREG=1\r\n"u8);
                break;
            case ModemAction.Cgreg:
                SendModemCommand(device, "AT+CGREG=1\r\n"u8);
                break;
            case ModemAction.Cgdcont:
                SendCgdcont(device);
                break;
            case ModemAction.Cgatt:
                SendModemCommand(device, "AT+CGATT=1\r\n"u8);
                break;
            case ModemAction.Dial:
                SendModemCommand(device, "ATD*99***1#\r\n"u8);
                device.TimerValue = DefaultMaxDialTime;
                break;
            case ModemAction.Connected:
                Log("PPP: Modem connected to peer.");
                EvaluateLcpState(device, LcpEvent.Up, receiver);
                break;
            case ModemAction.Disconnected:
                Log("PPP: Modem disconnected.");
                SendSerial(device, "+++ATH\r\n"u8);
                EvaluateLcpState(device, LcpEvent.Down, receiver);
                break;
        }
    }

    private static void StartModemTimer(PicoPppDevice device)
    {
        device.TimerFlags |= ModemTimer;
        device.TimerValue = DefaultTimer;
    }

    private static void SendSerial(PicoPppDevice device, ReadOnlySpan<byte> command)
    {
        if (device.SerialSend is { } send)
        {
            fixed (byte* buffer = command)
                send(device, buffer, command.Length);
        }
    }

    private static void SendModemCommand(PicoPppDevice device, ReadOnlySpan<byte> command)
    {
        SendSerial(device, command);
        StartModemTimer(device);
    }

    private static void SendCgdcont(PicoPppDevice device)
    {
        if (device.SerialSend is not null)
        {
            ReadOnlySpan<byte> prefix = "AT+CGDCONT=1,\"IP\",\""u8;
            ReadOnlySpan<byte> suffix = "\",,,\r\n"u8;
            ReadOnlySpan<byte> apn = device.Apn;
            int end = apn.IndexOf((byte)0);
            if (end >= 0)
                apn = apn[..end];

            Span<byte> command = stackalloc byte[200];
            prefix.CopyTo(command);
            apn.CopyTo(command[prefix.Length..]);
            suffix.CopyTo(command[(prefix.Length + apn.Length)..]);
            SendSerial(device, command[..(prefix.Length + apn.Length + suffix.Length)]);
        }
        StartModemTimer(device);
    }

#if PICOTCP_PPP_SUPPORT_QUERIES
    private static void SendCgattQuery(PicoPppDevice device) => SendModemCommand(device, "AT+CGATT?\r\n"u8);
    private static void SendCgdcontQuery(PicoPppDevice device) => SendModemCommand(device, "AT+CGDCONT?\r\n"u8);
    private static void SendCgregQuery(PicoPppDevice device) => SendModemCommand(device, "AT+CGREG?\r\n"u8);
    private static void SendCregQuery(PicoPppDevice device) => SendModemCommand(device, "AT+CREG?\r\n"u8);
#endif

    private void ReceiveModem(PicoPppDevice device, ReadOnlySpan<byte> response, IPicoPppNetwork receiver)
    {
        int end = response.IndexOf((byte)0);
        if (end >= 0)
            response = response[..end];
#if PPP_DEBUG
        Log($"PPP: Recv: '{System.Text.Encoding.ASCII.GetString(response)}'");
#endif
        if (response.SequenceEqual("OK"u8))
            EvaluateModemState(device, PicoPppModemEvent.Ok, receiver);
        if (response.SequenceEqual("ERROR"u8))
            EvaluateModemState(device, PicoPppModemEvent.Stop, receiver);
        if (response.StartsWith("CONNECT"u8))
            EvaluateModemState(device, PicoPppModemEvent.Connect, receiver);
    }

    internal void CheckModemTimeout(PicoPppDevice device, IPicoPppNetwork receiver)
    {
        if ((device.TimerFlags & ModemTimer) != 0 && device.TimerValue == 0)
        {
            device.TimerFlags &= unchecked((byte)~ModemTimer);
            EvaluateModemState(device, PicoPppModemEvent.Timeout, receiver);
        }
    }

    internal int Poll(PicoDevice device, int score, PicoStack stack, IPicoPppNetwork receiver)
    {
        var ppp = (PicoPppDevice)device;
        PicoPppSerialRead? read = ppp.SerialReceive;
        if (read is null)
            return score;

        do
        {
            if (_receiveLength == ReceiveBuffer.Length)
            {
                _receiveLength = 0;
                _controlEscape = false;
            }

            int result;
            fixed (byte* buffer = &ReceiveBuffer[_receiveLength])
                result = read(device, buffer, 1);
            if (result <= 0)
                break;

#if DEBUG_PPP
            Dump(stack, ReceiveBuffer.AsSpan(_receiveLength, 1), false);
#endif
            byte value = ReceiveBuffer[_receiveLength];
            if (ppp.ModemState == PicoPppModemState.Connected)
            {
                if (value == Flag)
                {
                    if (_controlEscape)
                    {
                        Log($"Illegal sequence, ppp_recv_buf[{_receiveLength}] = {value}");
                        _controlEscape = false;
                        _receiveLength = 0;
                    }

                    if (_receiveLength > 1)
                    {
                        ReceiveData(ppp, ReceiveBuffer.AsSpan(0, _receiveLength), stack, receiver);
                        score--;
                        _receiveLength = 0;
                    }
                }
                else if (_controlEscape)
                {
                    ReceiveBuffer[_receiveLength++] ^= 0x20;
                    _controlEscape = false;
                }
                else if (value == Escape)
                {
                    _controlEscape = true;
                }
                else
                {
                    _receiveLength++;
                }
            }
            else if (value == AtS3)
            {
                _s3 = true;
                if (_receiveLength > 0)
                {
                    ReceiveBuffer[_receiveLength] = 0;
                    ReceiveModem(ppp, ReceiveBuffer.AsSpan(0, _receiveLength), receiver);
                    _receiveLength = 0;
                }
            }
            else if (value == AtS4)
            {
                if (!_s3)
                    _receiveLength++;
                _s3 = false;
            }
            else
            {
                _s3 = false;
                _receiveLength++;
            }
        }
        while (_receiveLength < ReceiveBuffer.Length && score > 0);
        return score;
    }

    private void ReceiveData(PicoPppDevice device, ReadOnlySpan<byte> packet, PicoStack stack, IPicoPppNetwork receiver)
    {
#if PPP_DEBUG
        Log($"PPP   <<<<< {Convert.ToHexString(packet)}");
#endif
        if (VerifyFcs(packet) != 0)
            return;

        packet = packet[..^FcsSize];
        if (packet.Length >= 2 && packet[0] == Address && packet[1] == Control)
            packet = packet[2..];

        ProcessPacketPayload(device, packet, stack, receiver);
    }

    private void ProcessPacketPayload(PicoPppDevice device, ReadOnlySpan<byte> packet, PicoStack stack, IPicoPppNetwork receiver)
    {
        if (packet.IsEmpty)
            return;

        if (packet[0] == 0xc0)
        {
            if (packet.Length > 1 && packet[1] == 0x21)
                ReceiveLcp(device, packet[2..], receiver);
            if (packet.Length > 1 && packet[1] == 0x23)
                ReceivePap(device, packet[2..], receiver);
            return;
        }

        if (packet[0] == 0xc2 && packet.Length > 1 && packet[1] == 0x23)
        {
            ReceiveChap(device, packet[2..], receiver);
            return;
        }

        if (packet[0] == 0x80)
        {
            if (packet.Length > 1 && packet[1] == 0x21)
                ReceiveIpcp(device, packet[2..], receiver);
            if (packet.Length > 1 && packet[1] == 0x57)
                ReceiveIpcp6(device, packet[2..]);
            return;
        }

        if (packet[0] == 0x00)
            packet = packet[1..];

        if (!packet.IsEmpty && packet[0] is 0x21 or 0x57)
        {
            fixed (byte* payload = packet[1..])
                stack.Receive(device, payload, (uint)(packet.Length - 1));
            return;
        }

#if PPP_DEBUG
        Log($"PPP: Unrecognized protocol {Convert.ToHexString(packet[..Math.Min(2, packet.Length)])}");
#endif
    }

    private static void ReceiveIpcp6(PicoPppDevice device, ReadOnlySpan<byte> packet)
    {
    }

    private const byte LcpRequestTimer = 0x04;
    private const byte LcpTerminateTimer = 0x08;
    private const byte MaxTerminate = 2;
    private const byte MaxConfigure = 10;
    private const int LcpHeaderSize = 4;
    private const int ControlPrefix = HeaderSize + ProtocolSlotSize;
    private const int ControlSuffix = FcsSize + 1;
    private const int LcpMru = 1;
    private const int LcpAsyncMap = 2;
    private const int LcpAuth = 3;
    private static ushort LcpProtocol => BitConverter.IsLittleEndian ? (ushort)0x21c0 : (ushort)0xc021;

    private enum LcpAction
    {
        None,
        LayerStarted,
        LayerFinished,
        LayerUp,
        LayerDown,
        SendConfigureRequest,
        SendConfigureAck,
        SendConfigureReject,
        SendTerminateRequest,
        SendTerminateAck,
        SendCodeReject,
        SendEchoReply,
        InitializeRestartCount,
        ZeroRestartCount,
    }

    private readonly record struct LcpTransition(
        LcpState State, LcpAction First = LcpAction.None, LcpAction Second = LcpAction.None, LcpAction Third = LcpAction.None);

    private static readonly LcpTransition[,] LcpTransitions =
    {
        {
            new(LcpState.Closed),
            new(LcpState.Initial),
            new(LcpState.Starting, LcpAction.LayerStarted),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
            new(LcpState.Initial),
        },
        {
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Initial, LcpAction.LayerFinished),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
            new(LcpState.Starting),
        },
        {
            new(LcpState.Closed),
            new(LcpState.Initial),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.Closed),
            new(LcpState.Closed),
            new(LcpState.Closed),
            new(LcpState.Closed, LcpAction.SendTerminateAck),
            new(LcpState.Closed, LcpAction.SendTerminateAck),
            new(LcpState.Closed, LcpAction.SendTerminateAck),
            new(LcpState.Closed, LcpAction.SendTerminateAck),
            new(LcpState.Closed, LcpAction.SendTerminateAck),
            new(LcpState.Closed),
            new(LcpState.Closed, LcpAction.SendCodeReject),
            new(LcpState.Closed),
            new(LcpState.Closed, LcpAction.LayerFinished),
            new(LcpState.Closed),
        },
        {
            new(LcpState.Stopped),
            new(LcpState.Starting, LcpAction.LayerStarted),
            new(LcpState.Stopped),
            new(LcpState.Closed),
            new(LcpState.Stopped),
            new(LcpState.Stopped),
            new(LcpState.AcknowledgeSent, LcpAction.SendConfigureRequest, LcpAction.SendConfigureAck),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest, LcpAction.SendConfigureReject),
            new(LcpState.Stopped, LcpAction.SendTerminateAck),
            new(LcpState.Stopped, LcpAction.SendTerminateAck),
            new(LcpState.Stopped, LcpAction.SendTerminateAck),
            new(LcpState.Stopped),
            new(LcpState.Stopped, LcpAction.SendCodeReject),
            new(LcpState.Stopped),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.Stopped),
        },
        {
            new(LcpState.Closing),
            new(LcpState.Initial),
            new(LcpState.Stopping),
            new(LcpState.Closing),
            new(LcpState.Closing, LcpAction.SendTerminateRequest),
            new(LcpState.Closed, LcpAction.LayerFinished),
            new(LcpState.Closing),
            new(LcpState.Closing),
            new(LcpState.Closing),
            new(LcpState.Closing),
            new(LcpState.Closing, LcpAction.SendTerminateAck),
            new(LcpState.Closed, LcpAction.LayerFinished),
            new(LcpState.Closing, LcpAction.SendCodeReject),
            new(LcpState.Closing),
            new(LcpState.Closed, LcpAction.LayerFinished),
            new(LcpState.Closing),
        },
        {
            new(LcpState.Stopping),
            new(LcpState.Starting),
            new(LcpState.Stopping),
            new(LcpState.Closing),
            new(LcpState.Stopping, LcpAction.SendTerminateRequest),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.Stopping),
            new(LcpState.Stopping),
            new(LcpState.Stopping),
            new(LcpState.Stopping),
            new(LcpState.Stopping, LcpAction.SendTerminateAck),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.Stopping, LcpAction.SendCodeReject),
            new(LcpState.Stopping),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.Stopping),
        },
        {
            new(LcpState.RequestSent),
            new(LcpState.Starting),
            new(LcpState.RequestSent),
            new(LcpState.Closing, LcpAction.SendTerminateRequest),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.AcknowledgeSent, LcpAction.SendConfigureAck),
            new(LcpState.RequestSent, LcpAction.SendConfigureReject),
            new(LcpState.AcknowledgeReceived, LcpAction.InitializeRestartCount),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.RequestSent, LcpAction.SendTerminateAck),
            new(LcpState.RequestSent),
            new(LcpState.RequestSent, LcpAction.SendCodeReject),
            new(LcpState.RequestSent),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.RequestSent),
        },
        {
            new(LcpState.AcknowledgeReceived),
            new(LcpState.Starting),
            new(LcpState.AcknowledgeReceived),
            new(LcpState.Closing, LcpAction.SendTerminateRequest),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.Opened, LcpAction.SendConfigureAck, LcpAction.LayerUp),
            new(LcpState.AcknowledgeReceived, LcpAction.SendConfigureReject),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.RequestSent, LcpAction.SendConfigureRequest),
            new(LcpState.RequestSent, LcpAction.SendTerminateAck),
            new(LcpState.RequestSent),
            new(LcpState.AcknowledgeReceived, LcpAction.SendCodeReject),
            new(LcpState.RequestSent),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.AcknowledgeReceived),
        },
        {
            new(LcpState.AcknowledgeSent),
            new(LcpState.Starting),
            new(LcpState.AcknowledgeSent),
            new(LcpState.Closing, LcpAction.SendTerminateRequest),
            new(LcpState.AcknowledgeSent, LcpAction.SendConfigureRequest),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.AcknowledgeSent, LcpAction.SendConfigureAck),
            new(LcpState.RequestSent, LcpAction.SendConfigureReject),
            new(LcpState.Opened, LcpAction.LayerUp),
            new(LcpState.AcknowledgeSent, LcpAction.SendConfigureRequest),
            new(LcpState.RequestSent, LcpAction.SendTerminateAck),
            new(LcpState.AcknowledgeSent),
            new(LcpState.AcknowledgeSent, LcpAction.SendCodeReject),
            new(LcpState.AcknowledgeSent),
            new(LcpState.Stopped, LcpAction.LayerFinished),
            new(LcpState.AcknowledgeSent),
        },
        {
            new(LcpState.Opened),
            new(LcpState.Starting, LcpAction.LayerDown),
            new(LcpState.Opened),
            new(LcpState.Closing, LcpAction.LayerDown, LcpAction.SendTerminateRequest),
            new(LcpState.Opened),
            new(LcpState.Opened),
            new(LcpState.AcknowledgeSent, LcpAction.LayerDown, LcpAction.SendTerminateRequest, LcpAction.SendConfigureAck),
            new(LcpState.RequestSent, LcpAction.LayerDown, LcpAction.SendConfigureRequest, LcpAction.SendConfigureReject),
            new(LcpState.Opened),
            new(LcpState.RequestSent, LcpAction.LayerDown, LcpAction.SendTerminateRequest),
            new(LcpState.Stopping, LcpAction.LayerDown, LcpAction.ZeroRestartCount, LcpAction.SendTerminateAck),
            new(LcpState.RequestSent, LcpAction.LayerDown, LcpAction.SendTerminateRequest),
            new(LcpState.Opened, LcpAction.SendCodeReject),
            new(LcpState.Opened),
            new(LcpState.Stopping, LcpAction.LayerDown, LcpAction.SendTerminateRequest),
            new(LcpState.Opened, LcpAction.SendEchoReply),
        },
    };

    internal void EvaluateLcpState(PicoPppDevice device, LcpEvent lcpEvent, IPicoPppNetwork receiver)
    {
        LcpTransition transition = LcpTransitions[(int)device.LcpState, (int)lcpEvent];
        device.LcpState = transition.State;
        if (LcpTransitions[(int)device.LcpState, (int)LcpEvent.TimeoutPositive].First == LcpAction.None)
            device.TimerFlags &= unchecked((byte)~(LcpRequestTimer | LcpTerminateTimer));

        ExecuteLcpAction(device, receiver, transition.First);
        ExecuteLcpAction(device, receiver, transition.Second);
        ExecuteLcpAction(device, receiver, transition.Third);
    }

    private void ExecuteLcpAction(PicoPppDevice device, IPicoPppNetwork receiver, LcpAction action)
    {
        switch (action)
        {
            case LcpAction.LayerStarted:
                EvaluateModemState(device, PicoPppModemEvent.Start, receiver);
                break;
            case LcpAction.LayerFinished:
                EvaluateModemState(device, PicoPppModemEvent.Stop, receiver);
                break;
            case LcpAction.LayerUp:
                switch (device.Auth)
                {
                    case 0: EvaluateAuthState(device, AuthEvent.UpNone, receiver); break;
                    case PapProtocol: EvaluateAuthState(device, AuthEvent.UpPap, receiver); break;
                    case ChapProtocol: EvaluateAuthState(device, AuthEvent.UpChap, receiver); break;
                    default: Log("PPP: Unknown authentication protocol."); break;
                }
                break;
            case LcpAction.LayerDown:
                EvaluateAuthState(device, AuthEvent.Down, receiver);
                break;
            case LcpAction.SendConfigureRequest:
                SendConfigureRequest(device);
                break;
            case LcpAction.SendConfigureAck:
                SendLcpReply(device, 2, true);
                break;
            case LcpAction.SendConfigureReject:
                SendConfigureReject(device);
                break;
            case LcpAction.SendTerminateRequest:
                SendTerminateRequest(device);
                break;
            case LcpAction.SendTerminateAck:
                SendLcpReply(device, 6, true);
                break;
            case LcpAction.SendCodeReject:
                break;
            case LcpAction.SendEchoReply:
                SendLcpReply(device, 10, false);
                break;
            case LcpAction.InitializeRestartCount:
                StartLcpTimer(device, LcpRequestTimer);
                break;
            case LcpAction.ZeroRestartCount:
                StartLcpTimer(device, 0);
                break;
        }
    }

    private static void StartLcpTimer(PicoPppDevice device, byte type)
    {
        device.TimerFlags |= type;
        if (device.TimerValue == 0)
            device.TimerValue = DefaultTimer;

        byte count = 0;
        if (type == LcpTerminateTimer)
            count = MaxTerminate;
        if (type == LcpRequestTimer)
            count = MaxConfigure;
        if (type == 0)
        {
            device.TimerFlags |= LcpRequestTimer;
            device.TimerCount = 0;
        }
        if (device.TimerCount == 0)
            device.TimerCount = count;
    }

    internal void CheckLcpTimeout(PicoPppDevice device, IPicoPppNetwork receiver)
    {
        if ((device.TimerFlags & (LcpRequestTimer | LcpTerminateTimer)) == 0 || device.TimerValue != 0)
            return;

        if (device.TimerCount == 0)
        {
            EvaluateLcpState(device, LcpEvent.TimeoutNegative, receiver);
        }
        else
        {
            EvaluateLcpState(device, LcpEvent.TimeoutPositive, receiver);
            device.TimerCount--;
        }
    }

    private static void SendConfigureRequest(PicoPppDevice device)
    {
        Span<byte> packet = stackalloc byte[ControlPrefix + 20 + ControlSuffix];
        Span<byte> request = packet[ControlPrefix..];
        request[0] = 1;
        request[1] = device.FrameId++;
        int size = LcpHeaderSize;

        if ((device.LocalLcpOptions & (1 << ProtocolCompression)) != 0)
        {
            request[size++] = ProtocolCompression;
            request[size++] = 2;
        }
        if ((device.LocalLcpOptions & (1 << LcpMru)) != 0)
        {
            request[size++] = LcpMru;
            request[size++] = 4;
            BinaryPrimitives.WriteUInt16BigEndian(request[size..], device.MaximumReceiveUnit);
            size += 2;
        }
        else
        {
            device.MaximumReceiveUnit = Mru;
        }
        if ((device.LocalLcpOptions & (1 << AddressControlCompression)) != 0)
        {
            request[size++] = AddressControlCompression;
            request[size++] = 2;
        }
        if ((device.LocalLcpOptions & (1 << LcpAsyncMap)) != 0)
        {
            request[size++] = LcpAsyncMap;
            request[size++] = 6;
            request.Slice(size, 4).Clear();
            size += 4;
        }

        BinaryPrimitives.WriteUInt16BigEndian(request[2..], (ushort)size);
        SendControl(device, LcpProtocol, packet[..(ControlPrefix + size + ControlSuffix)], true);
        device.TimerValue = DefaultTimer;
        StartLcpTimer(device, LcpRequestTimer);
    }

    private static ushort ReadLcpOptions(PicoPppDevice device, ReadOnlySpan<byte> packet, bool adjust)
    {
        ushort flags = 0;
        if (adjust)
            device.AsyncMap = uint.MaxValue;

        for (ReadOnlySpan<byte> opts = packet[LcpHeaderSize..]; opts.Length >= 2;)
        {
            byte type = opts[0];
            int length = opts[1];
            flags |= unchecked((ushort)(1u << type));

            if (length < 2 || length > opts.Length)
                break;

            if (adjust)
            {
                if (type == LcpMru && length >= 4)
                    device.MaximumReceiveUnit = BinaryPrimitives.ReadUInt16BigEndian(opts[2..]);
                if (type == LcpAuth && length >= 4)
                    device.Auth = BinaryPrimitives.ReadUInt16BigEndian(opts[2..]);
                if (type == LcpAsyncMap && length >= 6)
                    device.AsyncMap = BinaryPrimitives.ReadUInt32BigEndian(opts[2..]);
            }
            opts = opts[length..];
        }
        return flags;
    }

    private static void SendLcpReply(PicoPppDevice device, byte code, bool escapeAll)
    {
        ReadOnlySpan<byte> request = device.LastLcpRequest;
        if (request.Length < LcpHeaderSize)
            return;
        int size = BinaryPrimitives.ReadUInt16BigEndian(request[2..]);
        if (size < LcpHeaderSize || size > request.Length)
            return;

        Span<byte> reply = stackalloc byte[ControlPrefix + size + ControlSuffix];
        request[..size].CopyTo(reply[ControlPrefix..]);
        reply[ControlPrefix] = code;
        SendControl(device, LcpProtocol, reply, escapeAll);
    }

    private static void SendTerminateRequest(PicoPppDevice device)
    {
        Span<byte> packet = stackalloc byte[ControlPrefix + LcpHeaderSize + ControlSuffix];
        Span<byte> request = packet[ControlPrefix..];
        request[0] = 5;
        request[1] = device.FrameId++;
        BinaryPrimitives.WriteUInt16BigEndian(request[2..], LcpHeaderSize);
        SendControl(device, LcpProtocol, packet, true);
        StartLcpTimer(device, LcpTerminateTimer);
    }

    private static void SendConfigureReject(PicoPppDevice device)
    {
        ReadOnlySpan<byte> request = device.LastLcpRequest;
        const int capacity = 64;
        if (request.Length < LcpHeaderSize)
            return;

        Span<byte> packet = stackalloc byte[capacity];
        int size = LcpHeaderSize;
        for (ReadOnlySpan<byte> opts = request[LcpHeaderSize..]; opts.Length >= 2;)
        {
            int length = opts[1];
            if (length < 2 || length > opts.Length)
                break;
            if ((device.RejectedLcpOptions & (1u << opts[0])) != 0 || opts[0] > 8)
            {
                if (ControlPrefix + size + length + ControlSuffix > packet.Length)
                    return;
                opts[..length].CopyTo(packet[(ControlPrefix + size)..]);
                size += length;
            }
            opts = opts[length..];
        }

        Span<byte> response = packet[ControlPrefix..];
        response[0] = 4;
        response[1] = request[1];
        BinaryPrimitives.WriteUInt16BigEndian(response[2..], (ushort)size);
        SendControl(device, LcpProtocol, packet[..(ControlPrefix + size + ControlSuffix)], true);
    }

    internal void ReceiveLcp(PicoPppDevice device, ReadOnlySpan<byte> packet, IPicoPppNetwork receiver)
    {
        if (packet.Length < LcpHeaderSize)
            return;

        switch (packet[0])
        {
            case 1:
                ushort flags = ReadLcpOptions(device, packet, true);
                device.LastLcpRequest = packet.ToArray();
                device.RejectedLcpOptions = unchecked((ushort)(flags & ~device.LocalLcpOptions));
                if (device.RejectedLcpOptions != 0)
                {
                    EvaluateLcpState(device, LcpEvent.ConfigureRequestNegative, receiver);
                }
                else
                {
                    device.PeerLcpOptions = flags;
                    EvaluateLcpState(device, LcpEvent.ConfigureRequestPositive, receiver);
                }
                break;
            case 2:
                EvaluateLcpState(device, LcpEvent.ConfigureAck, receiver);
                break;
            case 3:
                ReadLcpOptions(device, packet, true);
                EvaluateLcpState(device, LcpEvent.ConfigureNakOrReject, receiver);
                break;
            case 4:
                device.LocalLcpOptions &= unchecked((ushort)~ReadLcpOptions(device, packet, false));
                EvaluateLcpState(device, LcpEvent.ConfigureNakOrReject, receiver);
                break;
            case 9:
                EvaluateLcpState(device, LcpEvent.EchoOrDiscard, receiver);
                break;
        }
    }

    private const ushort PapProtocol = 0xc023;
    private const ushort ChapProtocol = 0xc223;
    private const byte AuthTimer = 0x10;
    private const int AuthHeaderSize = 4;
    private const int ChapDigestSize = 16;

    private enum AuthAction { None, Authenticate, Deauthenticate, Abort, Request, Response, StartTimer }

    private readonly record struct AuthTransition(AuthState State, AuthAction First = AuthAction.None, AuthAction Second = AuthAction.None);

    private static readonly AuthTransition[,] AuthTransitions =
    {
        {
            new(AuthState.Authenticated, AuthAction.Authenticate),
            new(AuthState.RequestSent, AuthAction.Request, AuthAction.StartTimer),
            new(AuthState.Starting),
            new(AuthState.Initial),
            new(AuthState.Initial),
            new(AuthState.Initial),
            new(AuthState.Initial, AuthAction.Abort),
            new(AuthState.Initial),
        },
        {
            new(AuthState.Starting),
            new(AuthState.Starting),
            new(AuthState.Starting),
            new(AuthState.Initial, AuthAction.Deauthenticate),
            new(AuthState.ResponseSent, AuthAction.Response, AuthAction.StartTimer),
            new(AuthState.Starting, AuthAction.StartTimer),
            new(AuthState.Starting, AuthAction.Abort),
            new(AuthState.Initial, AuthAction.Request, AuthAction.StartTimer),
        },
        {
            new(AuthState.ResponseSent),
            new(AuthState.ResponseSent),
            new(AuthState.ResponseSent),
            new(AuthState.Initial, AuthAction.Deauthenticate),
            new(AuthState.ResponseSent, AuthAction.Response, AuthAction.StartTimer),
            new(AuthState.Authenticated, AuthAction.Authenticate),
            new(AuthState.Starting, AuthAction.Abort),
            new(AuthState.Starting, AuthAction.StartTimer),
        },
        {
            new(AuthState.RequestSent),
            new(AuthState.RequestSent),
            new(AuthState.RequestSent),
            new(AuthState.Initial, AuthAction.Deauthenticate),
            new(AuthState.RequestSent),
            new(AuthState.Authenticated, AuthAction.Authenticate),
            new(AuthState.RequestSent, AuthAction.Abort),
            new(AuthState.RequestSent, AuthAction.Request, AuthAction.StartTimer),
        },
        {
            new(AuthState.Authenticated),
            new(AuthState.Authenticated),
            new(AuthState.Authenticated),
            new(AuthState.Initial, AuthAction.Deauthenticate),
            new(AuthState.ResponseSent, AuthAction.Response),
            new(AuthState.Authenticated),
            new(AuthState.Authenticated),
            new(AuthState.Authenticated),
        },
    };

    internal void EvaluateAuthState(PicoPppDevice device, AuthEvent authEvent, IPicoPppNetwork receiver)
    {
        AuthTransition transition = AuthTransitions[(int)device.AuthState, (int)authEvent];
        device.AuthState = transition.State;
        ExecuteAuthAction(device, transition.First, receiver);
        ExecuteAuthAction(device, transition.Second, receiver);
    }

    private void ExecuteAuthAction(PicoPppDevice device, AuthAction action, IPicoPppNetwork receiver)
    {
        switch (action)
        {
            case AuthAction.Authenticate:
                Log("PPP: Authenticated.");
                device.IpcpAllowedFields = 0xffff;
                EvaluateIpcpState(device, IpcpEvent.Up, receiver);
                break;
            case AuthAction.Deauthenticate:
                Log("PPP: De-authenticated.");
                EvaluateIpcpState(device, IpcpEvent.Down, receiver);
                break;
            case AuthAction.Abort:
                Log("PPP: Authentication failed!");
                device.TimerFlags &= unchecked((byte)~AuthTimer);
                EvaluateLcpState(device, LcpEvent.Close, receiver);
                break;
            case AuthAction.Request:
                SendPapRequest(device);
                break;
            case AuthAction.Response:
                SendChapResponse(device);
                break;
            case AuthAction.StartTimer:
                device.TimerFlags |= AuthTimer;
                device.TimerValue = DefaultTimer;
                break;
        }
    }

    private static ReadOnlySpan<byte> CString(ReadOnlySpan<byte> buffer)
    {
        int zero = buffer.IndexOf((byte)0);
        return zero < 0 ? buffer : buffer[..zero];
    }

    private static ushort ConvertProtocol(ushort protocol) =>
        BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(protocol) : protocol;

    private static void SendPapRequest(PicoPppDevice device)
    {
        ReadOnlySpan<byte> username = CString(device.Username);
        ReadOnlySpan<byte> password = CString(device.Password);
        int length = AuthHeaderSize + 2 + username.Length + password.Length;
        Span<byte> frame = stackalloc byte[ControlPrefix + length + ControlSuffix];
        Span<byte> request = frame[ControlPrefix..];
        request[0] = 1;
        request[1] = device.FrameId++;
        BinaryPrimitives.WriteUInt16BigEndian(request[2..], (ushort)length);
        request[AuthHeaderSize] = (byte)username.Length;
        username.CopyTo(request[(AuthHeaderSize + 1)..]);
        int passwordOffset = AuthHeaderSize + 1 + username.Length;
        request[passwordOffset] = (byte)password.Length;
        password.CopyTo(request[(passwordOffset + 1)..]);
        Log("PAP: Sending authentication request.");
        SendControl(device, ConvertProtocol(PapProtocol), frame, false);
    }

    private static void SendChapResponse(PicoPppDevice device)
    {
        ReadOnlySpan<byte> request = device.LastChapChallenge;
        const int challengeOffset = AuthHeaderSize + 1;
        if (request.Length < challengeOffset)
            return;
        int challengeLength = request[AuthHeaderSize];
        if (challengeLength > request.Length - challengeOffset)
            return;

        ReadOnlySpan<byte> password = CString(device.Password);
        Span<byte> challenge = stackalloc byte[1 + password.Length + challengeLength];
        challenge[0] = request[1];
        password.CopyTo(challenge[1..]);
        request.Slice(challengeOffset, challengeLength).CopyTo(challenge[(1 + password.Length)..]);

        const int length = AuthHeaderSize + 1 + ChapDigestSize;
        Span<byte> frame = stackalloc byte[ControlPrefix + length + ControlSuffix];
        Span<byte> response = frame[ControlPrefix..];
        response[0] = 2;
        response[1] = request[1];
        BinaryPrimitives.WriteUInt16BigEndian(response[2..], length);
        response[AuthHeaderSize] = ChapDigestSize;
        Span<byte> digest = response.Slice(challengeOffset, ChapDigestSize);
        digest.Clear();
        PicoMd5.Sum(digest, challenge);
        Log("Sending CHAP RESPONSE");
        SendControl(device, ConvertProtocol(ChapProtocol), frame, false);
    }

    internal void ReceivePap(PicoPppDevice device, ReadOnlySpan<byte> packet, IPicoPppNetwork receiver)
    {
        if (packet.IsEmpty || device.Auth != PapProtocol)
            return;

        switch (packet[0])
        {
            case 2:
                Log("PAP: Received Authentication OK!");
                EvaluateAuthState(device, AuthEvent.Acknowledge, receiver);
                break;
            case 3:
                Log("PAP: Received Authentication Reject!");
                EvaluateAuthState(device, AuthEvent.Reject, receiver);
                break;
            default:
                Log($"PAP: Received invalid packet with code {packet[0]}");
                break;
        }
    }

    internal void ReceiveChap(PicoPppDevice device, ReadOnlySpan<byte> packet, IPicoPppNetwork receiver)
    {
        if (packet.IsEmpty || device.Auth != ChapProtocol)
            return;

        switch (packet[0])
        {
            case 1:
                Log("Received CHAP CHALLENGE");
                device.LastChapChallenge = packet.ToArray();
                EvaluateAuthState(device, AuthEvent.Challenge, receiver);
                break;
            case 3:
                Log("Received CHAP SUCCESS");
                EvaluateAuthState(device, AuthEvent.Acknowledge, receiver);
                break;
            case 4:
                Log("Received CHAP FAILURE");
                EvaluateAuthState(device, AuthEvent.Reject, receiver);
                break;
        }
    }

    internal void CheckAuthTimeout(PicoPppDevice device, IPicoPppNetwork receiver)
    {
        if ((device.TimerFlags & AuthTimer) != 0 && device.TimerValue == 0)
        {
            device.TimerFlags &= unchecked((byte)~AuthTimer);
            EvaluateAuthState(device, AuthEvent.Timeout, receiver);
        }
    }

    private const int IpcpHeaderSize = 4;
    private const int IpcpAddressSize = 6;
    private const int IpcpVjSize = 6;
    private const byte IpcpOptionVj = 0x02;
    private const byte IpcpOptionIp = 0x03;
    private const byte IpcpOptionDns1 = 0x81;
    private const byte IpcpOptionDns2 = 0x83;
    private const uint IpcpAllowIp = 0x01;
    private const byte IpcpTimer = 0x20;
    private const int DefaultMaxFailure = 5;
    private const ushort IpcpProtocol = 0x8021;
    internal static int DontRejectVj;

    private enum IpcpAction { None, Request, Acknowledge, NegativeAcknowledge, BringUp, BringDown, StartTimer }

    private readonly record struct IpcpTransition(PicoPppIpcpState State, IpcpAction First = IpcpAction.None,
        IpcpAction Second = IpcpAction.None, IpcpAction Third = IpcpAction.None);

    private static readonly IpcpTransition[,] IpcpTransitions =
    {
        {
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request, IpcpAction.StartTimer),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.Initial),
        },
        {
            new(PicoPppIpcpState.RequestSent),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.AcknowledgeSent, IpcpAction.Acknowledge),
            new(PicoPppIpcpState.RequestSent, IpcpAction.NegativeAcknowledge),
            new(PicoPppIpcpState.AcknowledgeReceived),
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request, IpcpAction.StartTimer),
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request, IpcpAction.StartTimer),
        },
        {
            new(PicoPppIpcpState.AcknowledgeReceived),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.Opened, IpcpAction.Acknowledge, IpcpAction.BringUp),
            new(PicoPppIpcpState.AcknowledgeReceived, IpcpAction.NegativeAcknowledge),
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request, IpcpAction.StartTimer),
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request, IpcpAction.StartTimer),
            new(PicoPppIpcpState.AcknowledgeReceived, IpcpAction.Request, IpcpAction.StartTimer),
        },
        {
            new(PicoPppIpcpState.AcknowledgeSent),
            new(PicoPppIpcpState.Initial),
            new(PicoPppIpcpState.AcknowledgeSent, IpcpAction.Acknowledge),
            new(PicoPppIpcpState.RequestSent, IpcpAction.NegativeAcknowledge),
            new(PicoPppIpcpState.Opened, IpcpAction.BringUp),
            new(PicoPppIpcpState.AcknowledgeSent, IpcpAction.Request, IpcpAction.StartTimer),
            new(PicoPppIpcpState.AcknowledgeSent, IpcpAction.Request, IpcpAction.StartTimer),
        },
        {
            new(PicoPppIpcpState.Opened),
            new(PicoPppIpcpState.Initial, IpcpAction.BringDown),
            new(PicoPppIpcpState.AcknowledgeSent, IpcpAction.BringDown, IpcpAction.Request, IpcpAction.Acknowledge),
            new(PicoPppIpcpState.RequestSent, IpcpAction.BringDown, IpcpAction.Request, IpcpAction.NegativeAcknowledge),
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request),
            new(PicoPppIpcpState.RequestSent, IpcpAction.Request),
            new(PicoPppIpcpState.Opened),
        },
    };

    internal void EvaluateIpcpState(PicoPppDevice device, IpcpEvent ipcpEvent, IPicoPppNetwork network)
    {
        IpcpTransition transition = IpcpTransitions[(int)device.IpcpState, (int)ipcpEvent];
        device.IpcpState = transition.State;
        ExecuteIpcpAction(device, transition.First, network);
        ExecuteIpcpAction(device, transition.Second, network);
        ExecuteIpcpAction(device, transition.Third, network);
    }

    private static void ExecuteIpcpAction(PicoPppDevice device, IpcpAction action, IPicoPppNetwork network)
    {
        switch (action)
        {
            case IpcpAction.Request:
                SendIpcpRequest(device);
                break;
            case IpcpAction.Acknowledge:
                SendIpcpAck(device);
                break;
            case IpcpAction.NegativeAcknowledge:
                SendIpcpNak(device);
                break;
            case IpcpAction.BringUp:
                Log("PPP: IPCP up.");
                if (device.IpcpIp != 0)
                    ConfigureIpv4(device, network);
                break;
            case IpcpAction.BringDown:
                Log("PPP: IPCP down.");
                break;
            case IpcpAction.StartTimer:
                device.TimerFlags |= IpcpTimer;
                device.TimerValue = DefaultTimer * DefaultMaxFailure;
                break;
        }
    }

    private static void ConfigureIpv4(PicoPppDevice device, IPicoPppNetwork network)
    {
        PicoIp4 mask = new() { Address = uint.MaxValue };
        network.AddIpv4Link(device, new PicoIp4 { Address = device.IpcpIp }, mask);
        network.AddIpv4Route(new PicoIp4 { Address = device.IpcpPeerIp }, mask, default, 1, network.GetIpv4Link(device));
#if PICO_SUPPORT_DNS_CLIENT
        network.AddDnsServer(new PicoIp4 { Address = device.IpcpDns1 });
        network.AddDnsServer(new PicoIp4 { Address = device.IpcpDns2 });
#endif
    }

    internal void CheckIpcpTimeout(PicoPppDevice device, IPicoPppNetwork network)
    {
        if ((device.TimerFlags & IpcpTimer) != 0 && device.TimerValue == 0)
        {
            device.TimerFlags &= unchecked((byte)~IpcpTimer);
            EvaluateIpcpState(device, IpcpEvent.Timeout, network);
        }
    }

    private static void SendIpcpAck(PicoPppDevice device)
    {
        ReadOnlySpan<byte> request = device.LastIpcpRequest;
        if (request.Length < IpcpHeaderSize)
            return;

        int length = BinaryPrimitives.ReadUInt16BigEndian(request[2..]);
        if (length < IpcpHeaderSize || length > request.Length)
            return;

        Span<byte> frame = stackalloc byte[ControlPrefix + length + ControlSuffix];
        request[..length].CopyTo(frame[ControlPrefix..]);
        frame[ControlPrefix] = 2;
        Log("Sending IPCP CONF ACK");
        SendControl(device, ConvertProtocol(IpcpProtocol), frame, false);
    }

    private static int AddIpcpAddress(Span<byte> destination, byte tag, uint address)
    {
        destination[0] = tag;
        destination[1] = IpcpAddressSize;
        if (BitConverter.IsLittleEndian)
            address = BinaryPrimitives.ReverseEndianness(address);
        BinaryPrimitives.WriteUInt32BigEndian(destination[2..], address);
        return IpcpAddressSize;
    }

    private static void SendIpcpRequest(PicoPppDevice device)
    {
        Span<byte> frame = stackalloc byte[ControlPrefix + IpcpHeaderSize + IpcpAddressSize + ControlSuffix];
        int length = IpcpHeaderSize + (device.IpcpIp != 0 ? IpcpAddressSize : 0);
        Span<byte> request = frame[ControlPrefix..];
        request.Clear();
        request[0] = 1;
        request[1] = device.FrameId++;
        BinaryPrimitives.WriteUInt16BigEndian(request[2..], (ushort)length);
        if ((device.IpcpAllowedFields & IpcpAllowIp) != 0)
            AddIpcpAddress(request[IpcpHeaderSize..], IpcpOptionIp, device.IpcpIp);

        Log($"Sending IPCP CONF REQ, ipcp size = {length}");
        SendControl(device, ConvertProtocol(IpcpProtocol), frame[..(ControlPrefix + length + ControlSuffix)], false);
    }

    private static void RejectIpcpVj(PicoPppDevice device, ReadOnlySpan<byte> packet)
    {
        for (ReadOnlySpan<byte> options = packet[IpcpHeaderSize..]; options.Length >= 2;)
        {
            int length = options[1];
            if (length < 2 || length > options.Length)
                return;
            if (options[0] == IpcpOptionVj)
            {
                if (length < IpcpVjSize)
                    return;
                const int size = IpcpHeaderSize + IpcpVjSize;
                Span<byte> frame = stackalloc byte[ControlPrefix + size + ControlSuffix];
                Span<byte> reply = frame[ControlPrefix..];
                reply[0] = 4;
                reply[1] = packet[1];
                BinaryPrimitives.WriteUInt16BigEndian(reply[2..], size);
                options[..IpcpVjSize].CopyTo(reply[IpcpHeaderSize..]);
                Log("Sending IPCP CONF REJ VJ");
                SendControl(device, ConvertProtocol(IpcpProtocol), frame, false);
                return;
            }
            options = options[length..];
        }
    }

    private static void SendIpcpNak(PicoPppDevice device)
    {
        ReadOnlySpan<byte> request = device.LastIpcpRequest;
        int size = IpcpHeaderSize;
        for (ReadOnlySpan<byte> options = request[IpcpHeaderSize..]; options.Length > 0; options = options[options[1]..])
        {
            if (options[0] is IpcpOptionIp or IpcpOptionDns1 or IpcpOptionDns2)
                size += IpcpAddressSize;
        }

        Span<byte> frame = stackalloc byte[ControlPrefix + size + ControlSuffix];
        Span<byte> reply = frame[ControlPrefix..];
        reply[0] = 3;
        reply[1] = request[1];
        BinaryPrimitives.WriteUInt16BigEndian(reply[2..], (ushort)size);
        int offset = IpcpHeaderSize;
        for (ReadOnlySpan<byte> options = request[IpcpHeaderSize..]; options.Length > 0; options = options[options[1]..])
        {
            switch (options[0])
            {
                case IpcpOptionIp: offset += AddIpcpAddress(reply[offset..], IpcpOptionIp, device.IpcpPeerIp); break;
                case IpcpOptionDns1: offset += AddIpcpAddress(reply[offset..], IpcpOptionDns1, device.IpcpDns1); break;
                case IpcpOptionDns2: offset += AddIpcpAddress(reply[offset..], IpcpOptionDns2, device.IpcpDns2); break;
            }
        }
        Log("Sending IPCP CONF NAK");
        SendControl(device, ConvertProtocol(IpcpProtocol), frame, false);
    }

    internal void ReceiveIpcp(PicoPppDevice device, ReadOnlySpan<byte> packet, IPicoPppNetwork network)
    {
        if (packet.Length < IpcpHeaderSize)
            return;
        byte code = packet[0];
        bool reject = false;
        bool nak = false;
        for (ReadOnlySpan<byte> options = packet[IpcpHeaderSize..]; !options.IsEmpty;)
        {
            if (options.Length < 2 || options[1] < 2 || options[1] > options.Length)
                return;
            if (options[0] == IpcpOptionVj && DontRejectVj == 0)
                reject = true;

            if (code != 4 && options[0] is IpcpOptionIp or IpcpOptionDns1 or IpcpOptionDns2)
            {
                if (options[1] < IpcpAddressSize)
                    return;
                uint actual = BitConverter.ToUInt32(options[2..]);
                uint expected = options[0] switch
                {
                    IpcpOptionDns1 => device.IpcpDns1,
                    IpcpOptionDns2 => device.IpcpDns2,
                    _ => packet[1] == device.FrameId - 1 ? device.IpcpIp : device.IpcpPeerIp,
                };
                nak |= actual != expected;
            }

            options = options[options[1]..];
        }

        if (reject)
        {
            RejectIpcpVj(device, packet);
            return;
        }

        device.LastIpcpRequest = packet.ToArray();
        if (nak)
        {
            SendIpcpNak(device);
            return;
        }

        switch (code)
        {
            case 2: EvaluateIpcpState(device, IpcpEvent.ConfigureAck, network); break;
            case 1: EvaluateIpcpState(device, IpcpEvent.ConfigureRequestPositive, network); break;
            case 3:
            case 4: EvaluateIpcpState(device, IpcpEvent.ConfigureNakOrReject, network); break;
        }
    }

    private const ulong TickInterval = 1000;
    private const int LcpMagic = 5;
    private readonly PicoStack _stack;
    private readonly IPicoPppNetwork _network;
    private readonly PicoStackTimer _timerCallback;
    private static int _deviceNumber;

    internal PicoPpp(PicoStack stack, IPicoPppNetwork network)
    {
        _stack = stack;
        _network = network;
        _timerCallback = Tick;
    }

    public PicoDevice? Create()
    {
        PicoPppDevice device;
        try
        {
            device = new PicoPppDevice();
        }
        catch (OutOfMemoryException)
        {
            return null;
        }

        byte[] name = System.Text.Encoding.ASCII.GetBytes(
            FormattableString.Invariant($"ppp{_deviceNumber++}"));
        if (_stack.Devices.Initialize(device, name, null) != 0)
            return null;

        bool created = false;
        try
        {
            device.Overhead = HeaderSize;
#if DEBUG_PPP
            device.DiagnosticStack = _stack;
#endif
            device.Mtu = Mtu;
            device.Send = Send;
            device.Poll = PollDevice;
            device.LinkState = LinkState;
            device.FrameId = (byte)(_stack.Random() % 0xff);
            device.ModemState = PicoPppModemState.Connected;
            device.LcpState = LcpState.Initial;
            device.AuthState = AuthState.Initial;
            device.IpcpState = PicoPppIpcpState.Initial;
            device.AsyncMap = uint.MaxValue;

            device.TimerId = _stack.AddTimer(TickInterval, _timerCallback, (nint)device.Identity);
            if (device.TimerId == 0)
            {
                Log("PPP: Failed to start tick timer");
                return null;
            }

            device.MaximumReceiveUnit = Mru;
            device.LocalLcpOptions = (1 << LcpMru) | (1 << ProtocolCompression)
                | (1 << AddressControlCompression) | (1 << LcpAsyncMap) | (1 << LcpMagic);

            created = true;
            return device;
        }
        finally
        {
            if (!created)
                Destroy(device);
        }
    }

    public void Destroy(PicoDevice? device)
    {
        if (device is null)
            return;

        var ppp = (PicoPppDevice)device;
        try
        {
#if DEBUG_PPP
            CloseDump();
#endif
            _stack.CancelTimer(ppp.TimerId);
            ppp.TimerId = 0;
        }
        finally
        {
            _stack.Devices.Destroy(device);
        }
    }

    private int PollDevice(PicoDevice device, int score) => Poll(device, score, _stack, _network);

    private static int LinkState(PicoDevice device) =>
        ((PicoPppDevice)device).IpcpState == PicoPppIpcpState.Opened ? 1 : 0;

    private void Tick(ulong timestamp, nint argument)
    {
        var device = (PicoPppDevice)PicoDevice.FromIdentity((void*)argument);
        if (device.TimerValue > 0)
            device.TimerValue--;

        CheckModemTimeout(device, _network);
        CheckLcpTimeout(device, _network);
        CheckAuthTimeout(device, _network);
        CheckIpcpTimeout(device, _network);

        if (device.AutoReconnect && device.LcpState == LcpState.Initial)
        {
            Log("(Re)connecting...");
            EvaluateLcpState(device, LcpEvent.Open, _network);
        }

        device.TimerId = _stack.AddTimer(TickInterval, _timerCallback, argument);
        if (device.TimerId == 0)
            Log("PPP: Failed to start tick timer");
    }

    public int Connect(PicoDevice device)
    {
        var ppp = (PicoPppDevice)device;
        Log("PPP: Modem connected to peer.");
        EvaluateLcpState(ppp, LcpEvent.Up, _network);
        EvaluateLcpState(ppp, LcpEvent.Open, _network);
        return 0;
    }

    public int Disconnect(PicoDevice device)
    {
        var ppp = (PicoPppDevice)device;
        ppp.AutoReconnect = false;
        EvaluateLcpState(ppp, LcpEvent.Close, _network);
#if PICO_SUPPORT_IPV4
        ((IPicoDeviceStack)_stack).CleanupIpv4Links(ppp);
#endif
        return 0;
    }

    public int SetSerialRead(PicoDevice? device, PicoPppSerialRead? read)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).SerialReceive = read;
        return 0;
    }

    public int SetSerialWrite(PicoDevice? device, PicoDeviceSend? write)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).SerialSend = write;
        return 0;
    }

    public int SetSerialSpeed(PicoDevice? device, PicoPppSerialSetSpeed? setSpeed)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).SerialSetSpeed = setSpeed;
        return 0;
    }

    public int SetApn(PicoDevice? device, byte* apn)
    {
        if (device is null || apn == null)
            return -1;
        CopyCString(((PicoPppDevice)device).Apn, apn);
        return 0;
    }

    public int SetUsername(PicoDevice? device, byte* username)
    {
        if (device is null || username == null)
            return -1;
        CopyCString(((PicoPppDevice)device).Username, username);
        return 0;
    }

    public int SetPassword(PicoDevice? device, byte* password)
    {
        if (device is null || password == null)
            return -1;
        CopyCString(((PicoPppDevice)device).Password, password);
        return 0;
    }

    private static void CopyCString(Span<byte> destination, byte* source)
    {
        Span<byte> field = destination[..^1];
        int copied = 0;
        while (copied < field.Length && source[copied] != 0)
        {
            field[copied] = source[copied];
            copied++;
        }
        field[copied..].Clear();
    }

    public int SetIp(PicoDevice? device, PicoIp4 ip)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).IpcpIp = ip.Address;
        return 0;
    }

    public int SetDns1(PicoDevice? device, PicoIp4 ip)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).IpcpDns1 = ip.Address;
        return 0;
    }

    public int SetDns2(PicoDevice? device, PicoIp4 ip)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).IpcpDns2 = ip.Address;
        return 0;
    }

    public int SetPeerIp(PicoDevice? device, PicoIp4 ip)
    {
        if (device is null)
            return -1;
        ((PicoPppDevice)device).IpcpPeerIp = ip.Address;
        return 0;
    }

    public void Deinitialize()
    {
        _deviceNumber = 0;
        Array.Clear(ReceiveBuffer);
    }

    [Conditional("PPP_DEBUG")]
    private static void Log(string message) => Trace.WriteLine(message);
}
