using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static partial class PicoDhcpCommon
{
    internal static partial int NextOption(ReadOnlySpan<byte> options, ref int offset)
    {
        byte code = options[offset];
        if (code == OptEnd)
            return -1;
        if (code == OptPad)
            return ++offset;
        offset += options[offset + 1] + OptionHeaderLength;
        return offset;
    }

    internal static partial bool AreOptionsValid(ReadOnlySpan<byte> options)
    {
        int offset = 0;
        while (offset < options.Length)
        {
            switch (options[offset])
            {
                case OptEnd:
                    return true;
                case OptPad:
                    offset++;
                    break;
                default:
                    offset++;
                    if (offset >= options.Length || options.Length - offset < options[offset] + 1)
                        return false;
                    offset += options[offset] + 1;
                    break;
            }
        }
        return false;
    }

    internal static partial byte WriteNetmask(Span<byte> option, uint address)
    {
        option[0] = OptNetmask;
        option[1] = NetmaskLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], address);
        return NetmaskLength;
    }

    internal static partial byte WriteRouter(Span<byte> option, uint address)
    {
        option[0] = OptRouter;
        option[1] = RouterLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], address);
        return RouterLength;
    }

    internal static partial byte WriteDns(Span<byte> option, uint address)
    {
        option[0] = OptDns;
        option[1] = DnsLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], address);
        return DnsLength;
    }

    internal static partial byte WriteBroadcast(Span<byte> option, uint address)
    {
        option[0] = OptBroadcast;
        option[1] = BroadcastLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], address);
        return BroadcastLength;
    }

    internal static partial byte WriteRequestedIp(Span<byte> option, uint address)
    {
        option[0] = OptRequestedIp;
        option[1] = RequestedIpLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], address);
        return RequestedIpLength;
    }

    internal static partial byte WriteLeaseTime(Span<byte> option, uint time)
    {
        option[0] = OptLeaseTime;
        option[1] = LeaseTimeLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], time);
        return LeaseTimeLength;
    }

    internal static partial byte WriteMessageType(Span<byte> option, byte type)
    {
        option[0] = OptMessageType;
        option[1] = MessageTypeLength - OptionHeaderLength;
        option[2] = type;
        return MessageTypeLength;
    }

    internal static partial byte WriteServerId(Span<byte> option, uint address)
    {
        option[0] = OptServerId;
        option[1] = ServerIdLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt32LittleEndian(option[2..], address);
        return ServerIdLength;
    }

    internal static partial byte WriteParameterList(Span<byte> option)
    {
        option[0] = OptParameterList;
        option[1] = ParameterListLength - OptionHeaderLength;
        option[2] = OptNetmask;
        option[3] = OptTime;
        option[4] = OptRouter;
        option[5] = OptHostname;
        option[6] = OptRenewalTime;
        option[7] = OptRebindingTime;
        option[8] = OptDns;
        return ParameterListLength;
    }

    internal static partial byte WriteMaximumMessageSize(Span<byte> option, ushort size)
    {
        option[0] = OptMaximumMessageSize;
        option[1] = MaximumMessageSizeLength - OptionHeaderLength;
        BinaryPrimitives.WriteUInt16BigEndian(option[2..], size);
        return MaximumMessageSizeLength;
    }

    internal static partial byte WriteEnd(Span<byte> option)
    {
        option[0] = OptEnd;
        return EndLength;
    }
}
