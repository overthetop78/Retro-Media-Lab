using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    public const int ContextSize = ChannelContextSize * 8 + 4 + 4 + 0x10000;

    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("PCM context buffer is too short.", nameof(state));
        int offset = 0;
        foreach (chan_t channel in pcm.chan)
        {
            state.Slice(offset, ChannelContextSize).Clear();
            Writechan_t(channel, state[offset..]);
            offset += ChannelContextSize;
        }
        BinaryPrimitives.WriteInt16LittleEndian(state[offset..], pcm.sampleOutput[0]); offset += 2;
        BinaryPrimitives.WriteInt16LittleEndian(state[offset..], pcm.sampleOutput[1]); offset += 2;
        state[offset++] = (byte)(pcm.BankOffset >> 12);
        state[offset++] = pcm.enabled;
        state[offset++] = pcm.status;
        state[offset++] = pcm.index;
        pcm.ram.CopyTo(state[offset..]);
        return offset + pcm.ram.Length;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("PCM context buffer is too short.", nameof(state));
        int offset = 0;
        foreach (chan_t channel in pcm.chan)
        {
            Readchan_t(channel, state[offset..]);
            offset += ChannelContextSize;
        }
        pcm.sampleOutput[0] = BinaryPrimitives.ReadInt16LittleEndian(state[offset..]); offset += 2;
        pcm.sampleOutput[1] = BinaryPrimitives.ReadInt16LittleEndian(state[offset..]); offset += 2;
        pcm.BankOffset = (state[offset++] & 15) << 12;
        pcm.enabled = state[offset++];
        pcm.status = state[offset++];
        pcm.index = (byte)(state[offset++] & 7);
        state.Slice(offset, pcm.ram.Length).CopyTo(pcm.ram);
        return offset + pcm.ram.Length;
    }

    private const int ChannelContextSize = 16;
    private static void Writechan_t(chan_t value, Span<byte> state)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(0), value.addr);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Slice(4), value.st);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(8), value.ls);
        BinaryPrimitives.WriteUInt16LittleEndian(state.Slice(10), value.fd);
        state[12] = unchecked((byte)value.env);
        state[13] = unchecked((byte)value.pan);
    }
    private static void Readchan_t(chan_t value, ReadOnlySpan<byte> state)
    {
        value.addr = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(0));
        value.st = BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(4));
        value.ls = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(8));
        value.fd = BinaryPrimitives.ReadUInt16LittleEndian(state.Slice(10));
        value.env = unchecked((byte)state[12]);
        value.pan = unchecked((byte)state[13]);
    }
}
