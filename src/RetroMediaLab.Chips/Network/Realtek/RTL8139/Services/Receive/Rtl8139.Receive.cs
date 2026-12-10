using System.Buffers.Binary;
using System.IO.Hashing;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static bool ReceiverEnabled(Rtl8139State state) => (state.ChipCommand & CmdRxEnb) != 0;
    internal static bool CanReceive(Rtl8139State state)
    {
        if (state.ClockEnabled == 0)
            return true;
        if (!ReceiverEnabled(state))
            return true;
        int available = (int)Mod2(unchecked(state.RxBufferSize + state.RxBufPtr - state.RxBufAddr), state.RxBufferSize);
        return available == 0 || available >= 1514 || (state.IntrMask & RxOverflow) != 0;
    }

    private static nint DoReceive(Rtl8139State state, scoped ReadOnlySpan<byte> buffer, bool interrupt)
    {
        int originalSize = buffer.Length;
        if (originalSize < 6)
            return -1;

        int size = originalSize;
        uint header = 0;
        Span<byte> padded = stackalloc byte[MinimumPacketSize + VlanHeaderLength];
        Log($"received len={size}");
        if (state.ClockEnabled == 0)
        {
            Log("stopped");
            return -1;
        }
        if (!ReceiverEnabled(state))
        {
            Log("receiver disabled");
            return -1;
        }
        if ((state.RxConfig & AcceptAllPhys) != 0)
        {
            Log("packet received in promiscuous mode");
        }
        else if (buffer[..6].SequenceEqual(BroadcastMac))
        {
            if ((state.RxConfig & AcceptBroadcast) == 0)
            {
                Log("broadcast packet rejected");
                return size;
            }
            header |= RxBroadcast;
            Log("broadcast packet received");
        }
        else if ((buffer[0] & 1) != 0)
        {
            if ((state.RxConfig & AcceptMulticast) == 0)
            {
                Log("multicast packet rejected");
                return size;
            }
            int multicast = (int)(NetCrc32(buffer[..6]) >> 26);
            if ((state.Mult[multicast >> 3] & (1 << (multicast & 7))) == 0)
            {
                Log("multicast address mismatch");
                return size;
            }
            header |= RxMulticast;
            Log("multicast packet received");
        }
        else if (state.Phys.AsSpan(0, 6).SequenceEqual(buffer[..6]))
        {
            if ((state.RxConfig & AcceptMyPhys) == 0)
            {
                Log("rejecting physical address matching packet");
                return size;
            }
            header |= RxPhysical;
            Log("physical address matching packet received");
        }
        else
        {
            Log("unknown packet");
            return size;
        }

        if (size < padded.Length)
        {
            buffer.CopyTo(padded);
            padded[size..].Clear();
            if (size < MinimumPacketSize)
                size = MinimumPacketSize;
            buffer = padded[..size];
        }
        Log("in ring Rx mode");
        uint available = Mod2(unchecked(state.RxBufferSize + state.RxBufPtr - state.RxBufAddr), state.RxBufferSize);
        if (available != 0 && AlignReceive((uint)size + 8) >= available)
        {
            Log($"rx overflow: rx buffer length {state.RxBufferSize} head 0x{state.RxBufAddr:x4} read 0x{state.RxBufPtr:x4} === available 0x{available:x4} need 0x{size + 8:x4}");
            state.IntrStatus |= RxOverflow;
            state.RxMissed++;
            UpdateIrq(state);
            return 0;
        }
        header |= RxStatusOK;
        header |= ((uint)(size + 4) << 16) & 0xffff0000;
        Span<byte> word = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(word, header);
        WriteReceiveBuffer(state, word);
        WriteReceiveBuffer(state, buffer);
        BinaryPrimitives.WriteUInt32LittleEndian(word, Crc32.HashToUInt32(buffer));
        WriteReceiveBuffer(state, word);
        state.RxBufAddr = Mod2(AlignReceive(state.RxBufAddr), state.RxBufferSize);
        Log($"received: rx buffer length {state.RxBufferSize} head 0x{state.RxBufAddr:x4} read 0x{state.RxBufPtr:x4}");
        state.IntrStatus |= RxOK;
        if (interrupt)
            UpdateIrq(state);
        return originalSize;
    }

    internal static nint Receive(Rtl8139State state, ReadOnlySpan<byte> buffer) =>
        DoReceive(state, buffer, true);
}
