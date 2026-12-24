using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{

    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, ContextSignature);
        BinaryPrimitives.WriteUInt32LittleEndian(state[ContextVersionOffset..], ContextVersion);
        BinaryPrimitives.WriteUInt32LittleEndian(state[ContextClockRatioOffset..], _clockRatio);
        BinaryPrimitives.WriteUInt32LittleEndian(state[ContextCyclesOffset..], _state.RenderedCycles);
        int offset = ContextHeaderSize;
        foreach (ChannelState channel in _state.Channels)
        {
            state.Slice(offset, ChannelContextSize).Clear();
            WriteChannel(channel, state[offset..]);
            offset += ChannelContextSize;
        }
        BinaryPrimitives.WriteInt16LittleEndian(state[offset..], _state.LastOutput[0]); offset += 2;
        BinaryPrimitives.WriteInt16LittleEndian(state[offset..], _state.LastOutput[1]); offset += 2;
        state[offset++] = (byte)(_state.BankOffset >> WaveBankShift);
        state[offset++] = _state.Enabled;
        state[offset++] = _state.ActiveChannels;
        state[offset++] = _state.SelectedChannel;
        _state.Ram.CopyTo(state[offset..]);
        return offset + _state.Ram.Length;
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize
            || BinaryPrimitives.ReadUInt32LittleEndian(state) != ContextSignature
            || BinaryPrimitives.ReadUInt32LittleEndian(state[ContextVersionOffset..]) != ContextVersion
            || BinaryPrimitives.ReadUInt32LittleEndian(state[ContextClockRatioOffset..]) != _clockRatio)
            return false;
        return state[ContextBankOffset] < WaveBankCount
            && (state[ContextEnabledOffset] & ~ChipEnableBit) == 0
            && state[ContextSelectedChannelOffset] < ChannelCount;
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException(null, nameof(state));
        _state.RenderedCycles = BinaryPrimitives.ReadUInt32LittleEndian(state[ContextCyclesOffset..]);
        int offset = ContextHeaderSize;
        foreach (ChannelState channel in _state.Channels)
        {
            ReadChannel(channel, state[offset..]);
            offset += ChannelContextSize;
        }
        _state.LastOutput[0] = BinaryPrimitives.ReadInt16LittleEndian(state[offset..]); offset += 2;
        _state.LastOutput[1] = BinaryPrimitives.ReadInt16LittleEndian(state[offset..]); offset += 2;
        _state.BankOffset = state[offset++] << WaveBankShift;
        _state.Enabled = state[offset++];
        _state.ActiveChannels = state[offset++];
        _state.SelectedChannel = state[offset++];
        state.Slice(offset, _state.Ram.Length).CopyTo(_state.Ram);
        return offset + _state.Ram.Length;
    }

    private static void WriteChannel(ChannelState value, Span<byte> state)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(state[ChannelPositionOffset..], value.Position);
        BinaryPrimitives.WriteUInt32LittleEndian(state[ChannelStartPositionOffset..], value.StartPosition);
        BinaryPrimitives.WriteUInt16LittleEndian(state[ChannelLoopStartOffset..], value.LoopStart);
        BinaryPrimitives.WriteUInt16LittleEndian(state[ChannelFrequencyOffset..], value.FrequencyDelta);
        state[ChannelEnvelopeOffset] = value.Envelope;
        state[ChannelPanOffset] = value.Pan;
    }
    private static void ReadChannel(ChannelState value, ReadOnlySpan<byte> state)
    {
        value.Position = BinaryPrimitives.ReadUInt32LittleEndian(state[ChannelPositionOffset..]);
        value.StartPosition = BinaryPrimitives.ReadUInt32LittleEndian(state[ChannelStartPositionOffset..]);
        value.LoopStart = BinaryPrimitives.ReadUInt16LittleEndian(state[ChannelLoopStartOffset..]);
        value.FrequencyDelta = BinaryPrimitives.ReadUInt16LittleEndian(state[ChannelFrequencyOffset..]);
        value.Envelope = state[ChannelEnvelopeOffset];
        value.Pan = state[ChannelPanOffset];
    }
}
